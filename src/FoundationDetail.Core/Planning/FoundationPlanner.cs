namespace FoundationDetail.Core;

/// <summary>Convierte un <see cref="FoundationDocument"/> válido en un <see cref="FoundationPlan"/>.</summary>
public static class FoundationPlanner
{
    /// <remarks>Llamar solo con un documento sin errores de validación.</remarks>
    public static FoundationPlan Build(FoundationDocument doc)
    {
        var levelElevations = doc.Levels
            .Where(l => !string.IsNullOrWhiteSpace(l.Name))
            .GroupBy(l => l.Name!, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First().ElevationM, StringComparer.OrdinalIgnoreCase);

        var notes = new List<string>();
        var families = new List<FamilyPlan>();

        foreach (var fam in doc.Families)
        {
            var typePlans = new List<TypePlan>();

            foreach (var type in fam.Types)
            {
                var instances = doc.Instances
                    .Where(i => i.Family == fam.Key && i.Type == type.Name)
                    .ToList();

                if (instances.Count > 1 && HasDifferentSoilData(instances))
                {
                    notes.Add($"Tipo '{type.Name}': las instancias tienen datos de suelo o capacidad distintos; " +
                              "los parámetros de tipo usan la primera instancia.");
                }

                var dims = type.Parameters;
                typePlans.Add(new TypePlan(
                    Name: type.Name!,
                    WidthM: dims?.WidthBM ?? 0,
                    LengthM: dims?.LengthLM ?? 0,
                    ThicknessM: dims?.ThicknessM ?? 0,
                    Shape: dims?.Shape,
                    Metadata: GeoMetadata.ForType(doc, instances.FirstOrDefault())));
            }

            families.Add(new FamilyPlan(
                Key: fam.Key!,
                FamilyName: SanitizeFileName(fam.FamilyNameHint ?? fam.Key!),
                Category: fam.RevitCategory ?? "Structural Foundations",
                Types: typePlans,
                TypeFields: GeoMetadata.TypeFields,
                InstanceFields: GeoMetadata.InstanceFields));
        }

        var levelFallback = 0.0;
        var instancePlans = new List<InstancePlan>();

        foreach (var inst in doc.Instances)
        {
            var pl = inst.Placement!;
            string levelName = pl.Level!;
            double levelElevation = levelElevations.TryGetValue(levelName, out var e) ? e : levelFallback;
            double baseElevation = pl.BaseElevationM ?? (levelElevation + (pl.OffsetM ?? 0.0));

            instancePlans.Add(new InstancePlan(
                Id: inst.Id!,
                Mark: string.IsNullOrWhiteSpace(inst.Name) ? inst.Id! : inst.Name!,
                FamilyKey: inst.Family!,
                TypeName: inst.Type!,
                XM: pl.XM,
                YM: pl.YM,
                RotationDeg: pl.RotationDeg,
                LevelName: levelName,
                LevelElevationM: levelElevation,
                BaseElevationM: baseElevation,
                TopElevationM: pl.TopElevationM,
                Metadata: GeoMetadata.ForInstance(inst, doc.Project?.InputFingerprint)));
        }

        return new FoundationPlan(families, instancePlans, notes, doc.Project?.InputFingerprint);
    }

    private static bool HasDifferentSoilData(IReadOnlyList<InstanceInfo> items)
    {
        static string Signature(InstanceInfo i) => string.Join("|",
            i.Geotechnical?.SoilAtBase?.Name,
            i.Geotechnical?.SoilAtBase?.PhiUsedDeg,
            i.Geotechnical?.SoilAtBase?.CUsedKPa,
            i.Analysis?.Bearing?.Method,
            i.Analysis?.Bearing?.FS);

        string first = Signature(items[0]);
        return items.Any(i => Signature(i) != first);
    }

    private static string SanitizeFileName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var clean = new string(name.Select(c => invalid.Contains(c) ? '_' : c).ToArray()).Trim();
        return clean.Length == 0 ? "Foundation" : clean;
    }
}
