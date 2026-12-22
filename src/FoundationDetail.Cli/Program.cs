using System.Globalization;
using FoundationDetail.Core;

// Modo "dry-run": valida el JSON y muestra lo que el add-in de Revit generaría, sin abrir Revit.
// Uso: FoundationDetail.Cli <archivo.json>
// Código de salida: 0 = correcto, 1 = uso incorrecto, 2 = el JSON tiene errores.

if (args.Length == 0)
{
    Console.Error.WriteLine("Uso: FoundationDetail.Cli <archivo.json>");
    return 1;
}

var inv = CultureInfo.InvariantCulture;
var result = FoundationImporter.Prepare(args[0]);
var report = result.Report;

Console.WriteLine($"Archivo: {args[0]}");
Console.WriteLine($"Validación: {report.CountOf(IssueSeverity.Error)} error(es), " +
                  $"{report.CountOf(IssueSeverity.Warning)} aviso(s), {report.CountOf(IssueSeverity.Info)} info");

foreach (var issue in report.Issues)
    Console.WriteLine($"  [{issue.Severity}] {issue.Scope}: {issue.Message}");

if (result.Plan is null)
{
    Console.WriteLine("No se genera plan: corrige los errores del JSON.");
    return 2;
}

var plan = result.Plan;

Console.WriteLine();
Console.WriteLine($"Familias: {plan.Families.Count}, tipos: {plan.Families.Sum(f => f.Types.Count)}, instancias: {plan.Instances.Count}");

foreach (var fam in plan.Families)
{
    Console.WriteLine();
    Console.WriteLine($"Familia '{fam.FamilyName}' (key: {fam.Key}, categoría: {fam.Category})");

    foreach (var type in fam.Types)
    {
        Console.WriteLine($"  Tipo '{type.Name}': B={Fmt(type.WidthM)} m, L={Fmt(type.LengthM)} m, t={Fmt(type.ThicknessM)} m");
        foreach (var m in type.Metadata)
            Console.WriteLine($"    {Describe(m)}");
    }
}

Console.WriteLine();
Console.WriteLine("Instancias:");
foreach (var inst in plan.Instances)
{
    Console.WriteLine($"  {inst.Mark} [{inst.TypeName}] X={Fmt(inst.XM)} Y={Fmt(inst.YM)} " +
                      $"base={Fmt(inst.BaseElevationM)} m (nivel {inst.LevelName}), giro={Fmt(inst.RotationDeg)}°");
    foreach (var m in inst.Metadata)
        Console.WriteLine($"    {Describe(m)}");
}

if (plan.Notes.Count > 0)
{
    Console.WriteLine();
    foreach (var note in plan.Notes)
        Console.WriteLine($"Nota: {note}");
}

return 0;

string Fmt(double value) => value.ToString("0.###", inv);

string Describe(MetadataValue m)
{
    if (!m.HasValue) return $"{m.Field.Name} = (vacío)";
    string value = m.Field.Kind == MetadataKind.Text
        ? m.Text!
        : Fmt(m.Number!.Value);
    string unit = string.IsNullOrEmpty(m.Field.UnitLabel) ? string.Empty : " " + m.Field.UnitLabel;
    return $"{m.Field.Name} = {value}{unit}";
}
