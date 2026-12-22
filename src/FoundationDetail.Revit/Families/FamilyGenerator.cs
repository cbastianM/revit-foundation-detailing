using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.DB;
using FoundationDetail.Core;
using FoundationDetail.Revit.Config;
using FoundationDetail.Revit.Reporting;

namespace FoundationDetail.Revit.Families
{
    /// <summary>Parámetro de dimensión de la familia (nombre tal como lo muestra Revit).</summary>
    internal sealed class DimensionBinding
    {
        public DimensionBinding(string name, bool isInstance)
        {
            Name = name;
            IsInstance = isInstance;
        }

        public string Name { get; }

        /// <summary>true = parámetro de ejemplar (se asigna por instancia); false = de tipo.</summary>
        public bool IsInstance { get; }
    }

    /// <summary>Familia generada y cargada en el proyecto, con los enlaces a sus parámetros de dimensión.</summary>
    internal sealed class GeneratedFamily
    {
        public GeneratedFamily(string key, string familyName, DimensionBinding width, DimensionBinding length, DimensionBinding thickness)
        {
            Key = key;
            FamilyName = familyName;
            Width = width;
            Length = length;
            Thickness = thickness;
        }

        public string Key { get; }
        public string FamilyName { get; }
        public DimensionBinding Width { get; }
        public DimensionBinding Length { get; }
        public DimensionBinding Thickness { get; }
    }

    /// <summary>
    /// Crea una familia por cada familia del JSON: copia la familia base de Revit, añade los parámetros geotécnicos,
    /// crea los tipos con sus dimensiones y la carga en el proyecto.
    /// </summary>
    internal sealed class FamilyGenerator
    {
        private readonly Application _app;
        private readonly Document _project;
        private readonly AddinSettings _settings;
        private readonly BuildReport _report;

        public FamilyGenerator(Application app, Document project, AddinSettings settings, BuildReport report)
        {
            _app = app;
            _project = project;
            _settings = settings;
            _report = report;
        }

        public GeneratedFamily Generate(FamilyPlan plan, string baseFamilyPath, string outputFolder)
        {
            string target = Path.Combine(outputFolder, plan.FamilyName + ".rfa");
            File.Copy(baseFamilyPath, target, overwrite: true);
            File.SetAttributes(target, FileAttributes.Normal);

            GeneratedFamily generated;
            Document famDoc = _app.OpenDocumentFile(target);
            try
            {
                generated = ConfigureFamily(famDoc, plan);
                famDoc.Save();
            }
            finally
            {
                famDoc.Close(false);
            }

            LoadIntoProject(target, plan.FamilyName);
            _report.AddInfo($"Familia '{plan.FamilyName}': {plan.Types.Count} tipo(s), guardada en {target}");
            return generated;
        }

        private GeneratedFamily ConfigureFamily(Document famDoc, FamilyPlan plan)
        {
            FamilyManager fm = famDoc.FamilyManager;
            GeneratedFamily result;

            using (var tx = new Transaction(famDoc, "FoundationDetail: parámetros y tipos"))
            {
                tx.Start();

                FamilyParameter width = FindDimension(fm, "ancho (B)", _settings.NamesFor("Width"));
                FamilyParameter length = FindDimension(fm, "largo (L)", _settings.NamesFor("Length"));
                FamilyParameter thickness = FindDimension(fm, "espesor", _settings.NamesFor("Thickness"));

                var fieldParams = new Dictionary<string, FamilyParameter>(StringComparer.OrdinalIgnoreCase);
                foreach (MetadataField field in plan.TypeFields)
                    fieldParams[field.Name] = EnsureParameter(fm, field, isInstance: false);
                foreach (MetadataField field in plan.InstanceFields)
                    fieldParams[field.Name] = EnsureParameter(fm, field, isInstance: true);

                foreach (TypePlan typePlan in plan.Types)
                {
                    FamilyType type = FindType(fm, typePlan.Name) ?? fm.NewType(typePlan.Name);
                    fm.CurrentType = type;

                    if (!width.IsInstance)
                        fm.Set(width, RevitUnitMap.ToInternal(typePlan.WidthM, MetadataKind.Length));
                    if (!length.IsInstance)
                        fm.Set(length, RevitUnitMap.ToInternal(typePlan.LengthM, MetadataKind.Length));
                    if (!thickness.IsInstance)
                        fm.Set(thickness, RevitUnitMap.ToInternal(typePlan.ThicknessM, MetadataKind.Length));

                    foreach (MetadataValue value in typePlan.Metadata)
                    {
                        if (!value.HasValue) continue;
                        if (!fieldParams.TryGetValue(value.Field.Name, out FamilyParameter parameter)) continue;
                        if (parameter.IsInstance) continue;

                        SetFamilyValue(fm, parameter, value);
                    }
                }

                // Quita los tipos heredados de la familia base que no existen en el JSON.
                var planTypeNames = new HashSet<string>(plan.Types.Select(t => t.Name), StringComparer.OrdinalIgnoreCase);
                foreach (FamilyType leftover in AllTypes(fm).Where(t => !planTypeNames.Contains(t.Name)).ToList())
                {
                    fm.CurrentType = leftover;
                    fm.DeleteCurrentType();
                }

                tx.Commit();

                result = new GeneratedFamily(
                    plan.Key,
                    plan.FamilyName,
                    new DimensionBinding(width.Definition.Name, width.IsInstance),
                    new DimensionBinding(length.Definition.Name, length.IsInstance),
                    new DimensionBinding(thickness.Definition.Name, thickness.IsInstance));
            }

            _report.AddInfo($"Familia '{plan.FamilyName}': dimensiones enlazadas a " +
                            $"'{result.Width.Name}', '{result.Length.Name}', '{result.Thickness.Name}'.");
            return result;
        }

        private void LoadIntoProject(string familyPath, string familyName)
        {
            using (var tx = new Transaction(_project, "FoundationDetail: cargar familia " + familyName))
            {
                tx.Start();
                bool loaded = _project.LoadFamily(familyPath, new OverwriteFamilyLoadOptions(), out Family _);
                if (!loaded)
                    throw new InvalidOperationException($"Revit no pudo cargar la familia '{familyName}' en el proyecto.");
                tx.Commit();
            }
        }

        private static FamilyParameter FindDimension(FamilyManager fm, string role, IReadOnlyList<string> candidates)
        {
            List<FamilyParameter> available = AllParameters(fm).ToList();

            foreach (string name in candidates)
            {
                FamilyParameter hit = available.FirstOrDefault(p =>
                    string.Equals(p.Definition.Name, name, StringComparison.OrdinalIgnoreCase));
                if (hit != null) return hit;
            }

            throw new InvalidOperationException(
                $"No se encontró el parámetro de {role} en la familia base. " +
                $"Buscados: {string.Join(", ", candidates)}. " +
                $"Disponibles: {string.Join(", ", available.Select(p => p.Definition.Name))}. " +
                "Ajusta 'parameterNames' en FoundationDetail.settings.json.");
        }

        private static FamilyParameter EnsureParameter(FamilyManager fm, MetadataField field, bool isInstance)
        {
            FamilyParameter existing = AllParameters(fm).FirstOrDefault(p =>
                string.Equals(p.Definition.Name, field.Name, StringComparison.OrdinalIgnoreCase));
            if (existing != null) return existing;

            return fm.AddParameter(field.Name, GroupTypeId.Data, RevitUnitMap.SpecFor(field.Kind), isInstance);
        }

        private static void SetFamilyValue(FamilyManager fm, FamilyParameter parameter, MetadataValue value)
        {
            if (value.Field.Kind == MetadataKind.Text)
                fm.Set(parameter, value.Text);
            else
                fm.Set(parameter, RevitUnitMap.ToInternal(value.Number.Value, value.Field.Kind));
        }

        private static FamilyType FindType(FamilyManager fm, string name) =>
            AllTypes(fm).FirstOrDefault(t => string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase));

        private static IEnumerable<FamilyType> AllTypes(FamilyManager fm) => fm.Types.Cast<FamilyType>();

        private static IEnumerable<FamilyParameter> AllParameters(FamilyManager fm) => fm.Parameters.Cast<FamilyParameter>();
    }

    /// <summary>Sobrescribe la familia si ya existe en el proyecto, para que una re-importación actualice los tipos.</summary>
    internal sealed class OverwriteFamilyLoadOptions : IFamilyLoadOptions
    {
        public bool OnFamilyFound(bool familyInUse, out bool overwriteParameterValues)
        {
            overwriteParameterValues = true;
            return true;
        }

        public bool OnSharedFamilyFound(Family sharedFamily, bool familyInUse, out FamilySource source, out bool overwriteParameterValues)
        {
            source = FamilySource.Family;
            overwriteParameterValues = true;
            return true;
        }
    }
}
