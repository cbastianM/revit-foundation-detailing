namespace FoundationDetail.Core;

/// <summary>Resultado de preparar un JSON: documento, informe de validación y plan (solo si no hay errores).</summary>
public sealed record ImportResult(FoundationDocument? Document, ValidationReport Report, FoundationPlan? Plan);

/// <summary>Punto de entrada único del núcleo: leer, validar y planificar.</summary>
public static class FoundationImporter
{
    public static ImportResult Prepare(string path)
    {
        FoundationDocument doc;
        try
        {
            doc = FoundationJsonReader.Read(path);
        }
        catch (Exception ex) when (ex is FormatException or IOException or UnauthorizedAccessException)
        {
            var failed = new ValidationReport();
            failed.Error("archivo", ex.Message);
            return new ImportResult(null, failed, null);
        }

        var report = FoundationValidator.Validate(doc);
        if (report.HasErrors)
            return new ImportResult(doc, report, null);

        var plan = FoundationPlanner.Build(doc);
        foreach (var note in plan.Notes)
            report.Warning("plan", note);

        return new ImportResult(doc, report, plan);
    }
}
