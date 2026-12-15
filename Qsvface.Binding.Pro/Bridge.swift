import AVFoundation
import CoreImage
import Foundation
import UIKit
#if QSV_PRO
import QSVFacePro
#else
import QSVFace
#endif

private final class Engine {
    private let sdk: QsvFace
    private let lock = NSLock()
    init(_ license: String) throws { sdk = try QsvFace(license: license) }

    func analyze(_ image: CGImage, mirrored: Bool, includePreview: Bool = false) throws -> String {
        lock.lock()
        defer { lock.unlock() }
        let input = try FaceImage(image)
        let faces = try sdk.detect(input)
        let results = try faces.map { face -> [String: Any] in
            let rect = face.bounds
            var result: [String: Any] = ["left": rect.minX, "top": rect.minY, "right": rect.maxX,
                "bottom": rect.maxY, "sharpness": face.sharpness]
            if faces.count == 1 {
                result["liveness"] = try sdk.checkLiveness(input, face: face).score
                result["template"] = try sdk.extractTemplate(input, face: face).serialized().base64EncodedString()
                let side = min(max(rect.width, rect.height) * 1.4, CGFloat(min(image.width, image.height)))
                let left = min(max(0, rect.midX - side / 2), CGFloat(image.width) - side)
                let top = min(max(0, rect.midY - side / 2), CGFloat(image.height) - side)
                if side > 0, let faceImage = image.cropping(to: CGRect(x: left, y: top, width: side, height: side).integral),
                   let jpeg = UIImage(cgImage: faceImage, scale: 1, orientation: mirrored ? .upMirrored : .up)
                       .jpegData(compressionQuality: 0.85) {
                    result["crop"] = "data:image/jpeg;base64," + jpeg.base64EncodedString()
                }
#if QSV_PRO
                let attributes = try sdk.analyzeAttributes(input, face: face)
                result["attributes"] = ["age": attributes.ageYears, "gender": String(describing: attributes.gender).capitalized,
                    "expression": String(describing: attributes.emotion).capitalized, "mask": attributes.hasMask,
                    "glasses": attributes.hasGlasses, "leftEyeOpen": attributes.isImageLeftEyeOpen,
                    "rightEyeOpen": attributes.isImageRightEyeOpen, "yaw": attributes.yaw,
                    "pitch": attributes.pitch, "roll": attributes.roll] as [String: Any]
#endif
            }
            return result
        }
        var payload: [String: Any] = ["faces": results, "frameWidth": image.width,
            "frameHeight": image.height, "mirrored": mirrored]
        if includePreview {
            // A downscaled copy of the photo with a box drawn around each detected face.
            let scale = min(1, 1024 / CGFloat(max(image.width, image.height)))
            let size = CGSize(width: max(1, (CGFloat(image.width) * scale).rounded()),
                              height: max(1, (CGFloat(image.height) * scale).rounded()))
            let format = UIGraphicsImageRendererFormat(); format.scale = 1
            let rendered = UIGraphicsImageRenderer(size: size, format: format).image { context in
                UIImage(cgImage: image).draw(in: CGRect(origin: .zero, size: size))
                context.cgContext.setStrokeColor(UIColor(red: 109 / 255, green: 213 / 255, blue: 140 / 255, alpha: 1).cgColor)
                context.cgContext.setLineWidth(max(2, max(size.width, size.height) / 190))
                for face in faces {
                    let r = face.bounds
                    let box = CGRect(x: r.minX * scale, y: r.minY * scale, width: r.width * scale, height: r.height * scale)
                    context.cgContext.addPath(UIBezierPath(roundedRect: box, cornerRadius: 6).cgPath)
                    context.cgContext.strokePath()
                }
            }
            if let jpeg = rendered.jpegData(compressionQuality: 0.85) {
                payload["preview"] = "data:image/jpeg;base64," + jpeg.base64EncodedString()
            }
        }
        let json = try JSONSerialization.data(withJSONObject: payload)
        return String(decoding: json, as: UTF8.self)
    }
}

private struct InvalidImage: LocalizedError {
    var errorDescription: String? { "The image could not be decoded." }
}

private func loadPhoto(_ path: String) throws -> CGImage {
    guard let photo = UIImage(contentsOfFile: path), photo.size.width > 0, photo.size.height > 0 else {
        throw InvalidImage()
    }
    let scale = min(1, 1600 / max(photo.size.width, photo.size.height))
    let size = CGSize(width: max(1, (photo.size.width * scale).rounded()),
                      height: max(1, (photo.size.height * scale).rounded()))
    let format = UIGraphicsImageRendererFormat()
    format.scale = 1
    let upright = UIGraphicsImageRenderer(size: size, format: format).image { _ in
        photo.draw(in: CGRect(origin: .zero, size: size))
    }
    guard let image = upright.cgImage else { throw InvalidImage() }
    return image
}

@_cdecl("qsv_maui_create")
public func createEngine(_ license: UnsafePointer<CChar>, _ error: UnsafeMutablePointer<UnsafeMutablePointer<CChar>?>) -> UnsafeMutableRawPointer? {
    do { return Unmanaged.passRetained(try Engine(String(cString: license))).toOpaque() }
    catch let failure { error.pointee = strdup(failure.localizedDescription); return nil }
}

@_cdecl("qsv_maui_analyze")
public func analyzePhoto(_ handle: UnsafeMutableRawPointer, _ path: UnsafePointer<CChar>,
                         _ error: UnsafeMutablePointer<UnsafeMutablePointer<CChar>?>) -> UnsafeMutablePointer<CChar>? {
    do {
        let engine = Unmanaged<Engine>.fromOpaque(handle).takeUnretainedValue()
        return strdup(try engine.analyze(loadPhoto(String(cString: path)), mirrored: false, includePreview: true))
    } catch let failure { error.pointee = strdup(failure.localizedDescription); return nil }
}

@_cdecl("qsv_maui_verify")
public func verifyTemplates(_ first: UnsafePointer<CChar>, _ second: UnsafePointer<CChar>) -> Float {
    guard let a = Data(base64Encoded: String(cString: first)), let b = Data(base64Encoded: String(cString: second)),
          let firstTemplate = try? FaceTemplate(serialized: a), let secondTemplate = try? FaceTemplate(serialized: b) else { return -1 }
    return FaceTemplate.verify(firstTemplate, secondTemplate)
}

@_cdecl("qsv_maui_free")
public func freeString(_ value: UnsafeMutablePointer<CChar>?) { free(value) }

private final class Preview: UIView {
    override class var layerClass: AnyClass { AVCaptureVideoPreviewLayer.self }
    var cameraLayer: AVCaptureVideoPreviewLayer { layer as! AVCaptureVideoPreviewLayer }
}

private final class Camera: NSObject, AVCaptureVideoDataOutputSampleBufferDelegate {
    let view = Preview(frame: .zero)
    private let engine: Engine
    private let session = AVCaptureSession()
    private let queue = DispatchQueue(label: "ai.qazsmartvision.maui.camera", qos: .userInitiated)
    private let context = CIContext()
    private let lock = NSLock()
    private var latest: String?
    private var input: AVCaptureDeviceInput?
    private var output: AVCaptureVideoDataOutput?
    private var front = true
    private var stopped = false
    private var lastFrame = CFAbsoluteTime(0)

    init(_ engine: Engine) {
        self.engine = engine
        super.init()
        view.backgroundColor = .black
        view.cameraLayer.session = session
        view.cameraLayer.videoGravity = .resizeAspectFill
    }

    func configure(front: Bool) {
        queue.async {
            guard !self.stopped else { return }
            let desired: AVCaptureDevice.Position = front ? .front : .back
            if self.input?.device.position == desired { return }
            self.session.beginConfiguration()
            self.session.sessionPreset = .vga640x480
            if let old = self.input { self.session.removeInput(old) }
            self.input = nil
            if let device = AVCaptureDevice.default(.builtInWideAngleCamera, for: .video, position: desired),
               let input = try? AVCaptureDeviceInput(device: device), self.session.canAddInput(input) {
                self.session.addInput(input)
                self.input = input
                self.front = front
            }
            if self.output == nil {
                let output = AVCaptureVideoDataOutput()
                output.alwaysDiscardsLateVideoFrames = true
                output.videoSettings = [kCVPixelBufferPixelFormatTypeKey as String: kCVPixelFormatType_32BGRA]
                if self.session.canAddOutput(output) {
                    self.session.addOutput(output)
                    output.setSampleBufferDelegate(self, queue: self.queue)
                    self.output = output
                }
            }
            if let connection = self.output?.connection(with: .video) {
                if connection.isVideoOrientationSupported { connection.videoOrientation = .portrait }
                if connection.isVideoMirroringSupported {
                    connection.automaticallyAdjustsVideoMirroring = false
                    connection.isVideoMirrored = false
                }
            }
            self.session.commitConfiguration()
            DispatchQueue.main.async {
                if let connection = self.view.cameraLayer.connection {
                    if connection.isVideoOrientationSupported { connection.videoOrientation = .portrait }
                    if connection.isVideoMirroringSupported {
                        connection.automaticallyAdjustsVideoMirroring = false
                        connection.isVideoMirrored = front
                    }
                }
            }
            if self.input != nil, !self.session.isRunning { self.session.startRunning() }
        }
    }

    func stop() {
        queue.async {
            self.stopped = true
            self.output?.setSampleBufferDelegate(nil, queue: nil)
            if self.session.isRunning { self.session.stopRunning() }
        }
    }

    func take() -> String? {
        lock.lock()
        defer { lock.unlock() }
        let frame = latest
        latest = nil
        return frame
    }

    func captureOutput(_ output: AVCaptureOutput, didOutput buffer: CMSampleBuffer, from connection: AVCaptureConnection) {
        let now = CFAbsoluteTimeGetCurrent()
        guard !stopped, now - lastFrame >= 0.10, let pixels = CMSampleBufferGetImageBuffer(buffer) else { return }
        lastFrame = now
        let image = CIImage(cvPixelBuffer: pixels)
        guard let cgImage = context.createCGImage(image, from: image.extent),
              let result = try? engine.analyze(cgImage, mirrored: front) else { return }
        lock.lock()
        latest = result
        lock.unlock()
    }
}

@_cdecl("qsv_maui_camera_create")
public func createCamera(_ handle: UnsafeMutableRawPointer) -> UnsafeMutableRawPointer {
    let engine = Unmanaged<Engine>.fromOpaque(handle).takeUnretainedValue()
    return Unmanaged.passRetained(Camera(engine)).toOpaque()
}

@_cdecl("qsv_maui_camera_view")
public func cameraView(_ handle: UnsafeMutableRawPointer) -> UnsafeMutableRawPointer {
    Unmanaged.passUnretained(Unmanaged<Camera>.fromOpaque(handle).takeUnretainedValue().view).toOpaque()
}

@_cdecl("qsv_maui_camera_lens")
public func setCameraLens(_ handle: UnsafeMutableRawPointer, _ front: Int32) {
    Unmanaged<Camera>.fromOpaque(handle).takeUnretainedValue().configure(front: front != 0)
}

@_cdecl("qsv_maui_camera_frame")
public func takeCameraFrame(_ handle: UnsafeMutableRawPointer) -> UnsafeMutablePointer<CChar>? {
    guard let frame = Unmanaged<Camera>.fromOpaque(handle).takeUnretainedValue().take() else { return nil }
    return strdup(frame)
}

@_cdecl("qsv_maui_camera_close")
public func closeCamera(_ handle: UnsafeMutableRawPointer) {
    Unmanaged<Camera>.fromOpaque(handle).takeRetainedValue().stop()
}
