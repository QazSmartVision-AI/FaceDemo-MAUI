<div align="center">

<img src="https://github.com/user-attachments/assets/68c41b0f-2298-420b-b847-31165faaa502" alt="QazSmartVision.ai" width="480">

# Face SDK for .NET MAUI

**On-device face detection, sharpness scoring, passive liveness, and face recognition for Android and iPhone.**  
**Face SDK Pro** adds face attribute analysis. Models run locally and the SDK checks licenses offline.

![.NET MAUI 10](https://img.shields.io/badge/.NET%20MAUI-10-512BD4?logo=dotnet&logoColor=white)
![Android 7.0+](https://img.shields.io/badge/Android-7.0%2B%20(API%2024)-3DDC84?logo=android&logoColor=white)
![Android ARM ABIs](https://img.shields.io/badge/Android%20ABI-arm64--v8a%20%7C%20armeabi--v7a-blue)
![iOS 16+](https://img.shields.io/badge/iOS-16%2B-000000?logo=apple&logoColor=white)
![On-device](https://img.shields.io/badge/processing-on--device-success)

[SDK highlights](#sdk-highlights) · [Sample apps](#sample-apps) · [SDK editions](#sdk-editions) · [Build and run](#build-and-run) · [Using the SDK](#using-the-sdk) · [Licenses](#licenses)

</div>

## SDK highlights

- 🎯 **High accuracy.** Dedicated models for detection, landmarks, liveness and recognition.
  Passive liveness works from a single image, so users don't have to blink or turn their head,
  and it catches screen attacks, such as a face shown on an **iPhone screen**.
- ⚡ **Fast.** Models load once, in a few hundred milliseconds. After that, each call runs in
  real time on the phone, fast enough for the live camera.
- 📦 **Small footprint.** All of Face SDK's models together are less than **30 MB**. Face SDK Pro
  adds the face attribute models.
- 🔒 **Private and offline.** Images and face templates never leave the device. There's no
  server to run and no network connection to depend on.
- 🧩 **One C# API for both platforms.** The `Qsvface.Binding` and `Qsvface.Binding.Pro` projects
  wrap the native SDK (AAR on Android, XCFramework with a Swift bridge on iOS). Templates made on
  one platform match templates made on the other.

## Sample apps

```text
FaceDemo-MAUI/
├── FaceDemo/             Face Demo for Android and iOS
├── FaceDemoPro/          Face Demo Pro for Android and iOS
├── Quickstart/           SDK exercises (Android and iOS) and shared Quickstart code
├── Quickstart_pro/       SDK exercises with Pro attributes (Android and iOS)
├── Qsvface.Binding/      Face SDK package: Android AAR binding, iOS XCFramework, Swift bridge
│   └── QSVFace.xcframework/
└── Qsvface.Binding.Pro/  Face SDK Pro package: Android AAR binding, iOS XCFramework, Swift bridge
    └── QSVFacePro.xcframework/
```

Each binding project is a self-contained native package (the MAUI counterpart to the plugins in
the Flutter, React Native, and Ionic demos): the Android AAR binding, the iOS `*.xcframework`, and
the iOS Swift bridge (`Bridge.swift`, `IosNative.cs`, `Ios.targets`). Shared build settings live in
root-level `Qsv.props` and `MauiUi.cs`.

| App | Project | SDK edition | Platforms |
| --- | --- | --- | --- |
| Quickstart | [Quickstart](Quickstart/) | Face SDK | Android, iOS |
| Quickstart Pro | [Quickstart_pro](Quickstart_pro/) | Face SDK Pro | Android, iOS |
| Face Demo | [FaceDemo](FaceDemo/) | Face SDK | Android, iOS |
| Face Demo Pro | [FaceDemoPro](FaceDemoPro/) | Face SDK Pro | Android, iOS |

**Quickstart** walks through 1:1 verification and 1:N identification with camera or gallery photos. Each exercise shows the SDK calls and their results, including detection, sharpness, liveness, template extraction, and comparison scores. The 1:N exercise keeps enrolled templates in memory for the duration of the screen.

**Face Demo** enrolls faces from the camera or gallery and identifies people from photos or the live camera. Use **Enrolled faces** to review or delete local enrollment records. The live camera offers two modes.

- **Stop on match** opens a result screen when a live face matches an enrolled person. It displays the camera crop, enrolled photo, match score, liveness, and sharpness.
- **Real-time** keeps the camera open and updates the result panel as it analyzes frames.


## SDK editions

| Capability | Face SDK | Face SDK Pro |
| --- | :---: | :---: |
| Face detection with bounding boxes | ✓ | ✓ |
| Face sharpness score (OFIQ, 0–100) | ✓ | ✓ |
| Passive liveness score | ✓ | ✓ |
| Face templates and 1:1 verification | ✓ | ✓ |
| Estimated age, gender, expression, mask, eyewear, eye state, and head pose | — | ✓ |

The samples perform 1:N identification by comparing a probe template with each enrolled template and ranking the scores. The samples use **0.50** for liveness and **0.80** for a match.

## Build and run

Run the Android and iOS commands from the repository root with the **.NET 10 SDK**. Each app
multi-targets `net10.0-android` and (on macOS) `net10.0-ios`, so the commands below select a
platform with `-f`. Optionally narrow a project to one platform with `-p:QsvPlatform=android` or
`-p:QsvPlatform=ios` (useful if a `dotnet build` with no `-f` would otherwise attempt both).

### In an IDE (VS Code)

Install the **C# Dev Kit** and **.NET MAUI** extensions, open this folder, pick a launch config
(Face Demo / Face Demo Pro / Quickstart / Quickstart Pro) in **Run and Debug** (⇧⌘D), choose an
Android device/emulator in the status-bar **Debug Target** selector, and press **F5**.

These four configs are pinned to **Android** (`net10.0-android`) so F5 deploys to Android without
any iOS signing (`.vscode/launch.json`). Each app also has a **"… (iOS)"** config for
`net10.0-ios`. An iPhone must be a physical device — the Face SDK ships a device-only `ios-arm64`
slice, so simulators will not run it — and iOS deploys need an Apple signing identity and a
provisioning profile (see **iOS** below); VS Code can provision automatically once your Apple
account is added in Xcode (Xcode → Settings → Accounts).

### Android

Install the Android SDK, a JDK (17 or 21), and the .NET MAUI Android workload. The bundled SDK supports Android 7.0 (API 24) and later on ARM devices or ARM emulators. The APKs include `arm64-v8a` and `armeabi-v7a`.

```sh
dotnet workload install maui-android

dotnet build FaceDemo/FaceDemo.csproj -c Debug -f net10.0-android -p:EmbedAssembliesIntoApk=true
dotnet build FaceDemoPro/FaceDemoPro.csproj -c Debug -f net10.0-android -p:EmbedAssembliesIntoApk=true
dotnet build Quickstart/Quickstart.csproj -c Debug -f net10.0-android -p:EmbedAssembliesIntoApk=true
dotnet build Quickstart_pro/Quickstart_pro.csproj -c Debug -f net10.0-android -p:EmbedAssembliesIntoApk=true
```

Each project's `bin/Debug/net10.0-android/` directory contains a signed debug APK named `<application-id>-Signed.apk`. To install Face Demo on a connected device, run:

```sh
adb install -r FaceDemo/bin/Debug/net10.0-android/ai.qazsmartvision.facedemo-Signed.apk
```

### iOS

Use a Mac with an Xcode version compatible with the installed .NET for iOS workload. All four apps require iOS 16 or later and use the physical `ios-arm64` device slice of the SDK. The apps run in portrait orientation. Face Demo and Face Demo Pro include the live camera; the Quickstart apps are photo-only (gallery).

Each edition bundles its native SDKs in the same binding folder. Face Demo uses [QSVFace.xcframework](Qsvface.Binding/QSVFace.xcframework/) and Face Demo Pro uses [QSVFacePro.xcframework](Qsvface.Binding.Pro/QSVFacePro.xcframework/). The build compiles the Swift bridge and embeds the SDK for the selected edition.

```sh
dotnet workload install maui-ios

dotnet build FaceDemo/FaceDemo.csproj -c Debug -f net10.0-ios -r ios-arm64
dotnet build FaceDemoPro/FaceDemoPro.csproj -c Debug -f net10.0-ios -r ios-arm64
dotnet build Quickstart/Quickstart.csproj -c Debug -f net10.0-ios -r ios-arm64
dotnet build Quickstart_pro/Quickstart_pro.csproj -c Debug -f net10.0-ios -r ios-arm64
```

To verify the build without signing (no device install), add `-p:EnableCodeSigning=false`.

Use an Apple signing identity and a provisioning profile that covers the bundle identifier and target iPhone. Pass `CodesignKey` and `CodesignProvision` to select them explicitly. Add `-p:BuildIpa=true` to package an IPA under `bin/Debug/net10.0-ios/ios-arm64/`.

If your signing team uses a suffixed bundle ID, pass a matching value such as `-p:ApplicationId=ai.qazsmartvision.facedemo.acme`. The sample iOS license lookup accepts suffixes for the corresponding edition.

### Application IDs

| App | Android application ID | iOS default bundle identifier |
| --- | --- | --- |
| Face Demo | `ai.qazsmartvision.facedemo` | `ai.qazsmartvision.facedemo` |
| Face Demo Pro | `ai.qazsmartvision.facedemo.pro` | `ai.qazsmartvision.facedemo.pro` |
| Quickstart | `ai.qazsmartvision.quickstart` | `ai.qazsmartvision.quickstart` |
| Quickstart Pro | `ai.qazsmartvision.quickstart.pro` | `ai.qazsmartvision.quickstart.pro` |

## Using the SDK

**Android.** Reference [Qsvface.Binding](Qsvface.Binding/) or [Qsvface.Binding.Pro](Qsvface.Binding.Pro/) from your project. Each binding wraps the corresponding Android AAR. [Quickstart's photo analysis](Quickstart/Shared/PhotoSdk.cs) shows the C# calls in order. Create one engine and reuse it across photos.

```csharp
using AI.Qazsmartvision.Facesdk;

var sdk = QsvFace.Create(Android.App.Application.Context, license)
    ?? throw new InvalidOperationException("Could not create Face SDK.");

try
{
    var faces = sdk.Detect(bitmap);
    if (faces is { Count: 1 })
    {
        using var liveness = sdk.CheckLiveness(bitmap, faces[0])!;
        using var probe = sdk.ExtractTemplate(bitmap, faces[0])!;
        using var enrolled = FaceTemplate.FromByteArray(enrolledBytes);
        float score = FaceTemplate.Verify(probe, enrolled);
        bool matched = liveness.Score >= 0.50f && score >= 0.80f;
    }
}
finally
{
    sdk.Close();
    sdk.Dispose();
}
```

Store a template with `FaceTemplate.ToByteArray()` and restore it with `FaceTemplate.FromByteArray()`. For Pro, call `QsvFace.AnalyzeAttributes(bitmap, face)` after detection. Declare the camera permission in `AndroidManifest.xml` if your app uses the camera.

**iOS.** The iOS Swift bridge bundled in each binding project ([Qsvface.Binding](Qsvface.Binding/) / [Qsvface.Binding.Pro](Qsvface.Binding.Pro/)) compiles against the Swift SDK and exposes C-callable entry points for the C# app. It handles photo analysis, template comparison, and the AVFoundation live camera. [Face Demo's service](FaceDemo/Services/QsvService.cs) shows how the MAUI pages share the SDK workflow across platforms. Set `NSCameraUsageDescription` and `NSPhotoLibraryUsageDescription` in `Info.plist` for the corresponding features.

## Licenses

The SDK needs a license to run. Each license covers one SDK edition (Face SDK or Face SDK Pro), one
platform, and one or more application IDs (Android) or bundle identifiers (iOS). The sample apps
include development licenses for each app's identifier, valid through December 31, 2027, in
`Services/Licenses.cs` (Face Demo and Face Demo Pro) and `DevelopmentLicense.cs` (Quickstart). They
don't unlock your own app. The SDK checks the license locally against the edition, platform and app
identifier, and Apple provisioning is required in addition to the license for a signed iOS device build.

### Get a license

Licenses are per platform. If you ship on both Android and iOS, get one license for each.

**Free 30-day trial (self-service).** Sign up at [lic.qazsmartvision.com](https://lic.qazsmartvision.com/)
with your company name and work email. The sign-in code arrives by email. Then:

1. Choose **Face SDK** or **Face SDK Pro**, and **Android** or **iOS**.
2. Enter your application ID or bundle identifier, for example `com.yourcompany.yourapp`. You can
   enter several, one per line or separated by commas, or a prefix ending in `.*` to cover every
   ID under it.
3. Click **Generate trial license**. The key appears in a dialog. Copy it, and it stays under
   **License history**. Download the `.txt` file if you prefer.

Android application IDs use only letters, digits and underscores, and each part starts with a
letter, so a hyphen is rejected. iOS bundle identifiers use letters, digits, hyphens and dots, and
must not contain underscores. Use the IDs from your project's Android application ID and iOS
bundle identifier.

**Perpetual license (paid).** For a license with no expiry date, or for longer terms, email
[info@qazsmartvision.com](mailto:info@qazsmartvision.com) with your company, the platforms and
edition you need, and your application IDs or bundle identifiers. Our team issues the license after
payment, and it appears in your License history.

### Use your license

Replace the entry for your app in `Services/Licenses.cs` (or `DevelopmentLicense.cs` for a Quickstart
project), under the platform and ID of your app, then rebuild. Your license keys are private to your
company, so keep your copy of those files out of public source control.

The SDK binaries and bundled models are proprietary. For production use, request a license for your edition, platforms, and application or bundle IDs. [Email QazSmartVision](mailto:info@qazsmartvision.com)
