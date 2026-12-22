using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using FoundationDetail.Core;
using FoundationDetail.Revit.Config;
using FoundationDetail.Revit.Families;
using FoundationDetail.Revit.Placement;
using FoundationDetail.Revit.Reporting;

namespace FoundationDetail.Revit.Commands
{
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    public sealed class ImportFoundationsCommand : IExternalCommand
    {
        private enum ImportMode
        {
            Cancel,
            Add,
            Replace,
        }

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            try
            {
                return Run(commandData, ref message);
            }
            catch (Exception ex)
            {
                // Sin esto, Revit muestra un "Command Failure" genérico y oculta la causa.
                TaskDialog.Show("FoundationDetail", $"Error inesperado: {ex.Message}");
                return Result.Failed;
            }
        }

        private Result Run(ExternalCommandData commandData, ref string message)
        {
            UIApplication uiApp = commandData.Application;
            Document doc = uiApp.ActiveUIDocument?.Document;

            if (doc == null)
            {
                message = "Abre un proyecto antes de importar el JSON.";
                return Result.Failed;
            }

            if (doc.IsFamilyDocument)
            {
                message = "El comando solo funciona dentro de un proyecto, no dentro de una familia.";
                return Result.Failed;
            }

            string jsonPath = PickJsonFile();
            if (jsonPath == null)
                return Result.Cancelled;

            ImportResult import = FoundationImporter.Prepare(jsonPath);
            if (import.Plan == null)
            {
                ShowValidation(import.Report, jsonPath);
                return Result.Failed;
            }

            IList<FamilyInstance> existing = ExistingFoundations.Find(doc, import.Plan);
            ImportMode mode = ConfirmImport(import, jsonPath, existing);
            if (mode == ImportMode.Cancel)
                return Result.Cancelled;

            List<ElementId> replaceIds = mode == ImportMode.Replace
                ? existing.Select(e => e.Id).ToList()
                : null;

            var report = new BuildReport();
            try
            {
                string addinFolder = Path.GetDirectoryName(typeof(ImportFoundationsCommand).Assembly.Location);
                AddinSettings settings = AddinSettings.Load(addinFolder);
                string baseFamily = settings.ResolveBaseFamily(uiApp.Application.VersionNumber);
                string outputFolder = settings.ResolveOutputFolder();

                report.AddInfo($"Familia base: {baseFamily}");

                var generator = new FamilyGenerator(uiApp.Application, doc, settings, report);
                var families = new Dictionary<string, GeneratedFamily>(StringComparer.OrdinalIgnoreCase);
                foreach (FamilyPlan fam in import.Plan.Families)
                    families[fam.Key] = generator.Generate(fam, baseFamily, outputFolder);

                new FoundationPlacer(doc, report).Place(import.Plan, families, replaceIds);
            }
            catch (Exception ex)
            {
                report.AddError(ex.Message);
            }

            ShowReport(report, import.Report);
            return report.Placed > 0 ? Result.Succeeded : Result.Failed;
        }

        private static string PickJsonFile()
        {
            using (var dialog = new System.Windows.Forms.OpenFileDialog())
            {
                dialog.Title = "Selecciona el JSON exportado por CimentApp";
                dialog.Filter = "JSON de CimentApp (*.json)|*.json|Todos los archivos (*.*)|*.*";
                dialog.CheckFileExists = true;
                dialog.Multiselect = false;

                return dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK ? dialog.FileName : null;
            }
        }

        /// <summary>
        /// Muestra el resumen y los avisos. Si ya hay zapatas importadas, pregunta si reemplazarlas o añadir las nuevas.
        /// </summary>
        private static ImportMode ConfirmImport(ImportResult import, string jsonPath, IList<FamilyInstance> existing)
        {
            FoundationPlan plan = import.Plan;
            int typeCount = plan.Families.Sum(f => f.Types.Count);
            int warningCount = import.Report.Issues.Count(i => i.Severity != IssueSeverity.Info);

            var dialog = new TaskDialog("FoundationDetail")
            {
                MainInstruction = $"Generar {plan.Families.Count} familia(s), {typeCount} tipo(s) y {plan.Instances.Count} cimentación(es)",
                MainContent = $"Archivo: {Path.GetFileName(jsonPath)}\n" +
                              $"Familias: {string.Join(", ", plan.Families.Select(f => f.FamilyName))}\n" +
                              $"Avisos de validación y auditoría: {warningCount}",
            };

            if (warningCount > 0)
                dialog.ExpandedContent = FormatIssues(import.Report);

            if (existing.Count == 0)
            {
                dialog.CommonButtons = TaskDialogCommonButtons.Ok | TaskDialogCommonButtons.Cancel;
                dialog.DefaultButton = TaskDialogResult.Ok;
                return dialog.Show() == TaskDialogResult.Ok ? ImportMode.Add : ImportMode.Cancel;
            }

            int sameSource = existing.Count(fi =>
                !string.IsNullOrEmpty(plan.SourceFingerprint) &&
                ExistingFoundations.FingerprintOf(fi) == plan.SourceFingerprint);

            dialog.MainContent += "\n\n" +
                $"Ya hay {existing.Count} cimentación(es) importadas: " +
                (sameSource == existing.Count
                    ? "coinciden con este JSON."
                    : $"{existing.Count - sameSource} sin huella o de otra versión del JSON.");

            dialog.CommonButtons = TaskDialogCommonButtons.Cancel;
            dialog.AddCommandLink(TaskDialogCommandLinkId.CommandLink1, "Reemplazar",
                $"Borra las {existing.Count} anteriores y coloca las nuevas.");
            dialog.AddCommandLink(TaskDialogCommandLinkId.CommandLink2, "Añadir",
                "Coloca las nuevas y deja las anteriores (quedarán duplicadas).");

            TaskDialogResult result = dialog.Show();
            if (result == TaskDialogResult.CommandLink1) return ImportMode.Replace;
            if (result == TaskDialogResult.CommandLink2) return ImportMode.Add;
            return ImportMode.Cancel;
        }

        private static void ShowValidation(ValidationReport report, string jsonPath)
        {
            var dialog = new TaskDialog("FoundationDetail")
            {
                MainInstruction = "No se puede importar el JSON",
                MainContent = $"Archivo: {Path.GetFileName(jsonPath)}\nErrores: {report.CountOf(IssueSeverity.Error)}",
                ExpandedContent = FormatIssues(report),
                CommonButtons = TaskDialogCommonButtons.Close,
            };
            dialog.Show();
        }

        private static void ShowReport(BuildReport report, ValidationReport validation)
        {
            var lines = new List<string>();
            lines.AddRange(report.Info);
            lines.AddRange(report.Warnings.Select(w => "Aviso: " + w));
            lines.AddRange(report.Errors.Select(e => "Error: " + e));
            lines.Add(string.Empty);
            lines.Add("Avisos de validación y auditoría del JSON:");
            lines.AddRange(validation.Issues.Where(i => i.Severity != IssueSeverity.Info)
                .Select(i => $"  [{i.Severity}] {i.Scope}: {i.Message}"));

            var dialog = new TaskDialog("FoundationDetail")
            {
                MainInstruction = report.Errors.Count == 0
                    ? $"Cimentaciones colocadas: {report.Placed}"
                    : $"Importación terminada con {report.Errors.Count} error(es). Colocadas: {report.Placed}",
                MainContent = "Revisa el detalle para ver las familias, los avisos y los parámetros que no se pudieron escribir.",
                ExpandedContent = string.Join("\n", lines),
                CommonButtons = TaskDialogCommonButtons.Close,
            };
            dialog.Show();
        }

        private static string FormatIssues(ValidationReport report) =>
            string.Join("\n", report.Issues
                .Where(i => i.Severity != IssueSeverity.Info)
                .Select(i => $"[{i.Severity}] {i.Scope}: {i.Message}"));
    }
}
