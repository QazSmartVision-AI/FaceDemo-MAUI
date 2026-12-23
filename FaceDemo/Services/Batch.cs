namespace FaceDemo.Services;

/// <summary>The result for one face in a photo with several faces (enroll).</summary>
public sealed record EnrollOutcome(string Crop, string Name, bool Added, float? Score, int PhotoCount);

/// <summary>Batch enroll for a photo with more than one face.</summary>
public static class Batch
{
    private static readonly string[] FirstNames =
    {
        "Aruzhan", "Alikhan", "Aigerim", "Dana", "Timur", "Madina", "Yerlan", "Asel",
        "Alex", "Maria", "David", "Emma", "Lucas", "Sofia", "Leo", "Mia",
    };

    /// <summary>
    /// Enrolls every face in a photo with no name prompt. A face that matches an enrolled person (score at or
    /// above MatchThreshold) is added to that person; any other face becomes a new person with a random name.
    /// Faces are handled in order.
    /// </summary>
    public static List<EnrollOutcome> Enroll(QsvService qsv, string path)
    {
        var faces = qsv.AnalyzeEach(path);
        var taken = qsv.All().Select(p => p.Name).ToList();
        var outcomes = new List<EnrollOutcome>();
        foreach (var face in faces)
        {
            var best = qsv.Search(face.Template);
            if (best is { Score: >= QsvService.MatchThreshold })
            {
                var person = qsv.Enroll(best.Person.Name, face.Template, face.CropBase64);
                outcomes.Add(new EnrollOutcome(face.CropBase64, person.Name, true, best.Score, person.Templates.Count));
            }
            else
            {
                var name = RandomName(taken);
                taken.Add(name);
                var person = qsv.Enroll(name, face.Template, face.CropBase64);
                outcomes.Add(new EnrollOutcome(face.CropBase64, person.Name, false, null, person.Templates.Count));
            }
        }
        return outcomes;
    }

    private static string RandomName(IEnumerable<string> taken)
    {
        var used = taken.ToHashSet(StringComparer.OrdinalIgnoreCase);
        for (int attempt = 0; attempt < 200; attempt++)
        {
            var name = $"{FirstNames[Random.Shared.Next(FirstNames.Length)]} {Random.Shared.Next(10, 99)}";
            if (!used.Contains(name)) return name;
        }
        return $"Person {Guid.NewGuid():N}"[..12];
    }
}
