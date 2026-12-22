namespace FoundationDetail.Core;

/// <summary>Plan independiente de Revit: qué familias, tipos e instancias hay que generar.</summary>
public sealed record FoundationPlan(
    IReadOnlyList<FamilyPlan> Families,
    IReadOnlyList<InstancePlan> Instances,
    IReadOnlyList<string> Notes,
    string? SourceFingerprint);

public sealed record FamilyPlan(
    string Key,
    string FamilyName,
    string Category,
    IReadOnlyList<TypePlan> Types,
    IReadOnlyList<MetadataField> TypeFields,
    IReadOnlyList<MetadataField> InstanceFields);

public sealed record TypePlan(
    string Name,
    double WidthM,
    double LengthM,
    double ThicknessM,
    string? Shape,
    IReadOnlyList<MetadataValue> Metadata);

public sealed record InstancePlan(
    string Id,
    string Mark,
    string FamilyKey,
    string TypeName,
    double XM,
    double YM,
    double RotationDeg,
    string LevelName,
    double LevelElevationM,
    double BaseElevationM,
    double? TopElevationM,
    IReadOnlyList<MetadataValue> Metadata);
