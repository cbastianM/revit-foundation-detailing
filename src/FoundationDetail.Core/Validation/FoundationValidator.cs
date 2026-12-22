namespace FoundationDetail.Core;

public enum IssueSeverity
{
    Info,
    Warning,
    Error,
}

public sealed record ValidationIssue(IssueSeverity Severity, string Scope, string Message);

public sealed class ValidationReport
{
    private readonly List<ValidationIssue> _issues = new();

    public IReadOnlyList<ValidationIssue> Issues => _issues;

    public bool HasErrors => _issues.Any(i => i.Severity == IssueSeverity.Error);

    public int CountOf(IssueSeverity severity) => _issues.Count(i => i.Severity == severity);

    public void Add(IssueSeverity severity, string scope, string message) =>
        _issues.Add(new ValidationIssue(severity, scope, message));

    public void Error(string scope, string message) => Add(IssueSeverity.Error, scope, message);

    public void Warning(string scope, string message) => Add(IssueSeverity.Warning, scope, message);

    public void Info(string scope, string message) => Add(IssueSeverity.Info, scope, message);
}

/// <summary>Comprueba que el JSON sea coherente antes de tocar Revit.</summary>
public static class FoundationValidator
{
    private const string ExpectedSchema = "foundationapp.revit";

    public static ValidationReport Validate(FoundationDocument doc)
    {
        var report = new ValidationReport();

        ValidateSchemaAndUnits(doc, report);
        ValidateLevels(doc, report);
        ValidateFamilies(doc, report);
        ValidateInstances(doc, report);
        ValidateAuditIssues(doc, report);

        if (doc.Families.Count == 0) report.Error("families", "El JSON no define familias.");
        if (doc.Instances.Count == 0) report.Error("instances", "El JSON no tiene instancias que colocar.");

        if (!IsOk(doc.Audit?.Status))
            report.Warning("auditoría", $"Auditoría global con estado '{doc.Audit?.Status ?? "sin estado"}'.");

        return report;
    }

    private static void ValidateSchemaAndUnits(FoundationDocument doc, ValidationReport report)
    {
        if (!string.Equals(doc.Schema?.Name, ExpectedSchema, StringComparison.Ordinal))
            report.Error("schema", $"Esquema '{doc.Schema?.Name ?? "(vacío)"}' no soportado; se espera '{ExpectedSchema}'.");

        if (doc.Schema?.Version != "2.0")
            report.Error("schema", $"Versión de esquema '{doc.Schema?.Version ?? "(vacía)"}' no soportada; el add-in solo lee la versión 2.0.");

        RequireUnit(report, "longitud", doc.Units?.Length, "m");
        RequireUnit(report, "fuerza", doc.Units?.Force, "kN");
        RequireUnit(report, "tensión", doc.Units?.Stress, "kPa");
    }

    private static void RequireUnit(ValidationReport report, string magnitude, string? actual, string expected)
    {
        if (!string.Equals(actual, expected, StringComparison.Ordinal))
            report.Error("units", $"Unidad de {magnitude} '{actual ?? "(vacía)"}'; el add-in espera '{expected}'.");
    }

    private static void ValidateLevels(FoundationDocument doc, ValidationReport report)
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var level in doc.Levels)
        {
            if (string.IsNullOrWhiteSpace(level.Name))
            {
                report.Error("levels", "Hay un nivel sin nombre.");
                continue;
            }

            if (!names.Add(level.Name))
                report.Error("levels", $"Nivel '{level.Name}' duplicado.");
        }
    }

    private static void ValidateFamilies(FoundationDocument doc, ValidationReport report)
    {
        var keys = new HashSet<string>(StringComparer.Ordinal);

        foreach (var fam in doc.Families)
        {
            if (string.IsNullOrWhiteSpace(fam.Key))
            {
                report.Error("familias", "Una familia no tiene 'key'.");
                continue;
            }

            string scope = $"familia {fam.Key}";
            if (!keys.Add(fam.Key)) report.Error(scope, "Clave de familia duplicada.");
            if (string.IsNullOrWhiteSpace(fam.FamilyNameHint))
                report.Warning(scope, "Sin 'family_name_hint'; se usará la key como nombre de familia.");
            if (fam.Types.Count == 0)
            {
                report.Error(scope, "La familia no tiene tipos.");
                continue;
            }

            var typeNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var type in fam.Types)
            {
                string typeScope = $"{scope}, tipo {type.Name ?? "(sin nombre)"}";
                if (string.IsNullOrWhiteSpace(type.Name))
                {
                    report.Error(typeScope, "El tipo no tiene nombre.");
                    continue;
                }

                if (!typeNames.Add(type.Name)) report.Error(typeScope, "Nombre de tipo duplicado.");

                var p = type.Parameters;
                bool dimsOk = p?.WidthBM is > 0 && p.LengthLM is > 0 && p.ThicknessM is > 0;
                if (!dimsOk)
                    report.Error(typeScope, "Las dimensiones width_B_m, length_L_m y thickness_m deben existir y ser mayores que cero.");

                foreach (var id in type.InstanceIds)
                {
                    if (!doc.Instances.Any(i => i.Id == id))
                        report.Warning(typeScope, $"instance_ids referencia '{id}', que no existe en 'instances'.");
                }

                if (type.InstanceIds.Count == 0)
                    report.Info(typeScope, "El tipo no tiene instancias asociadas.");
            }
        }
    }

    private static void ValidateInstances(FoundationDocument doc, ValidationReport report)
    {
        var levelNames = doc.Levels
            .Where(l => !string.IsNullOrWhiteSpace(l.Name))
            .Select(l => l.Name!)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var ids = new HashSet<string>(StringComparer.Ordinal);

        foreach (var inst in doc.Instances)
        {
            if (string.IsNullOrWhiteSpace(inst.Id))
            {
                report.Error("instancias", "Una instancia no tiene 'id'.");
                continue;
            }

            string scope = $"instancia {inst.Id}";
            if (!ids.Add(inst.Id)) report.Error(scope, "Id de instancia duplicado.");

            var fam = doc.Families.FirstOrDefault(f => f.Key == inst.Family);
            if (fam is null)
            {
                report.Error(scope, $"Familia '{inst.Family ?? "(vacía)"}' no definida en 'families'.");
            }
            else if (!fam.Types.Any(t => t.Name == inst.Type))
            {
                report.Error(scope, $"Tipo '{inst.Type ?? "(vacío)"}' no existe en la familia '{inst.Family}'.");
            }
            else if (!fam.Types.Single(t => t.Name == inst.Type).InstanceIds.Contains(inst.Id))
            {
                report.Warning(scope, "La instancia no aparece en 'instance_ids' de su tipo.");
            }

            var pl = inst.Placement;
            if (pl is null)
            {
                report.Error(scope, "Falta el bloque 'placement'.");
            }
            else
            {
                if (string.IsNullOrWhiteSpace(pl.Level))
                    report.Error(scope, "Falta 'placement.level'.");
                else if (!levelNames.Contains(pl.Level))
                    report.Warning(scope, $"Nivel '{pl.Level}' no existe en 'levels'; se creará en Revit.");

                if (pl.BaseElevationM is null && pl.OffsetM is null)
                    report.Error(scope, "Falta la cota base (base_elevation_m u offset_m).");
            }

            var bearing = inst.Analysis?.Bearing;
            if (!IsOk(bearing?.Status))
                report.Warning(scope, $"Capacidad portante con estado '{bearing?.Status ?? "sin estado"}' (utilización {bearing?.Utilization:0.###}).");
            if (bearing?.QaKPa is null)
                report.Warning(scope, "Sin qa (capacidad admisible); el metadato quedará vacío.");

            var settlement = inst.Analysis?.Settlement;
            if (settlement is not null && !IsOk(settlement.TotalStatus ?? settlement.ElasticStatus))
                report.Warning(scope, $"Asiento con estado '{settlement.TotalStatus ?? settlement.ElasticStatus}'.");

            if (!IsOk(inst.Audit?.Status))
                report.Warning(scope, $"Auditoría de la instancia: '{inst.Audit?.Status ?? "sin estado"}'.");
        }
    }

    /// <summary>Muestra los avisos de auditoría de CimentApp. No bloquean la importación: se muestran para confirmar.</summary>
    private static void ValidateAuditIssues(FoundationDocument doc, ValidationReport report)
    {
        foreach (var issue in doc.Audit?.Issues ?? new List<AuditIssueInfo>())
            AddAuditIssue(report, "auditoría", issue);

        foreach (var inst in doc.Instances)
        {
            foreach (var issue in inst.Audit?.Issues ?? new List<AuditIssueInfo>())
                AddAuditIssue(report, issue.Instance ?? $"instancia {inst.Id}", issue);
        }
    }

    private static void AddAuditIssue(ValidationReport report, string scope, AuditIssueInfo issue)
    {
        string text = $"{issue.Code ?? "sin código"}: {issue.Message ?? string.Empty}";

        if (string.Equals(issue.Severity, "info", StringComparison.OrdinalIgnoreCase))
            report.Info(scope, text);
        else
            report.Warning(scope, $"({issue.Severity ?? "aviso"}) {text}");
    }

    private static bool IsOk(string? status) => string.Equals(status, "ok", StringComparison.OrdinalIgnoreCase);
}
