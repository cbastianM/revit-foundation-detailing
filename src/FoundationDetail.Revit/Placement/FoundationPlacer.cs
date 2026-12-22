using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using FoundationDetail.Core;
using FoundationDetail.Revit.Families;
using FoundationDetail.Revit.Reporting;

namespace FoundationDetail.Revit.Placement
{
    /// <summary>
    /// Coloca las zapatas en el proyecto. La posición final se corrige con la caja envolvente de cada ejemplar,
    /// así no depende de dónde tenga el origen la familia base.
    /// </summary>
    internal sealed class FoundationPlacer
    {
        private const double Epsilon = 1e-6;

        private readonly Document _doc;
        private readonly BuildReport _report;

        public FoundationPlacer(Document doc, BuildReport report)
        {
            _doc = doc;
            _report = report;
        }

        /// <param name="replaceIds">Zapatas de importaciones anteriores que se borran antes de colocar las nuevas. Null = no borrar.</param>
        public void Place(FoundationPlan plan, IReadOnlyDictionary<string, GeneratedFamily> families, IList<ElementId> replaceIds)
        {
            using (var tx = new Transaction(_doc, "FoundationDetail: colocar cimentaciones"))
            {
                tx.Start();

                if (replaceIds != null)
                {
                    List<ElementId> stillThere = replaceIds.Where(id => _doc.GetElement(id) != null).ToList();
                    if (stillThere.Count > 0)
                    {
                        _doc.Delete(stillThere);
                        _report.AddInfo($"Zapatas anteriores borradas: {stillThere.Count}.");
                    }
                }

                IReadOnlyDictionary<string, Level> levels = EnsureLevels(plan.Instances);
                IReadOnlyDictionary<string, Dictionary<string, FamilySymbol>> symbols = IndexSymbols();

                foreach (InstancePlan inst in plan.Instances)
                {
                    try
                    {
                        PlaceOne(inst, plan, families, levels, symbols);
                    }
                    catch (Exception ex)
                    {
                        _report.AddError($"Instancia {inst.Mark}: {ex.Message}");
                    }
                }

                tx.Commit();
            }
        }

        private void PlaceOne(
            InstancePlan inst,
            FoundationPlan plan,
            IReadOnlyDictionary<string, GeneratedFamily> families,
            IReadOnlyDictionary<string, Level> levels,
            IReadOnlyDictionary<string, Dictionary<string, FamilySymbol>> symbols)
        {
            GeneratedFamily family = families[inst.FamilyKey];
            TypePlan typePlan = plan.Families
                .First(f => f.Key == inst.FamilyKey)
                .Types.First(t => t.Name == inst.TypeName);

            FamilySymbol symbol = FindSymbol(symbols, family.FamilyName, typePlan.Name);
            if (!symbol.IsActive)
                symbol.Activate();

            var origin = new XYZ(ToFt(inst.XM), ToFt(inst.YM), ToFt(inst.BaseElevationM));
            FamilyInstance fi = _doc.Create.NewFamilyInstance(origin, symbol, levels[inst.LevelName], StructuralType.Footing);

            Parameter mark = fi.get_Parameter(BuiltInParameter.ALL_MODEL_MARK);
            if (mark != null && !mark.IsReadOnly)
                mark.Set(inst.Mark);

            SetInstanceDimension(fi, family.Width, typePlan.WidthM, inst.Mark);
            SetInstanceDimension(fi, family.Length, typePlan.LengthM, inst.Mark);
            SetInstanceDimension(fi, family.Thickness, typePlan.ThicknessM, inst.Mark);
            _doc.Regenerate();

            AlignToPlan(fi, inst);
            if (Math.Abs(inst.RotationDeg) > Epsilon)
                Rotate(fi, inst.RotationDeg);

            SetInstanceMetadata(fi, inst);
            _report.Placed++;
        }

        private Dictionary<string, Level> EnsureLevels(IReadOnlyList<InstancePlan> instances)
        {
            var existing = new FilteredElementCollector(_doc).OfClass(typeof(Level)).Cast<Level>().ToList();
            var result = new Dictionary<string, Level>(StringComparer.OrdinalIgnoreCase);

            foreach (var group in instances.GroupBy(i => i.LevelName, StringComparer.OrdinalIgnoreCase))
            {
                InstancePlan sample = group.First();
                Level level = existing.FirstOrDefault(l =>
                    string.Equals(l.Name, sample.LevelName, StringComparison.OrdinalIgnoreCase));

                if (level == null)
                {
                    level = Level.Create(_doc, ToFt(sample.LevelElevationM));
                    try
                    {
                        level.Name = sample.LevelName;
                    }
                    catch (Exception)
                    {
                        _report.AddWarning($"Nivel nuevo sin el nombre '{sample.LevelName}' (ya está en uso).");
                    }
                }

                result[sample.LevelName] = level;
            }

            return result;
        }

        private IReadOnlyDictionary<string, Dictionary<string, FamilySymbol>> IndexSymbols()
        {
            var index = new Dictionary<string, Dictionary<string, FamilySymbol>>(StringComparer.OrdinalIgnoreCase);

            foreach (FamilySymbol symbol in new FilteredElementCollector(_doc).OfClass(typeof(FamilySymbol)).Cast<FamilySymbol>())
            {
                if (!index.TryGetValue(symbol.FamilyName, out Dictionary<string, FamilySymbol> byType))
                {
                    byType = new Dictionary<string, FamilySymbol>(StringComparer.OrdinalIgnoreCase);
                    index[symbol.FamilyName] = byType;
                }

                byType[symbol.Name] = symbol;
            }

            return index;
        }

        private static FamilySymbol FindSymbol(
            IReadOnlyDictionary<string, Dictionary<string, FamilySymbol>> symbols,
            string familyName,
            string typeName)
        {
            if (symbols.TryGetValue(familyName, out Dictionary<string, FamilySymbol> byType)
                && byType.TryGetValue(typeName, out FamilySymbol symbol))
            {
                return symbol;
            }

            throw new InvalidOperationException($"No se encontró el tipo '{typeName}' de la familia '{familyName}' en el proyecto.");
        }

        private void SetInstanceDimension(FamilyInstance fi, DimensionBinding binding, double valueM, string mark)
        {
            if (binding == null || !binding.IsInstance) return;

            Parameter p = fi.LookupParameter(binding.Name);
            if (p == null || p.IsReadOnly)
            {
                _report.AddWarning($"{mark}: no se pudo asignar la dimensión '{binding.Name}' por ejemplar.");
                return;
            }

            p.Set(RevitUnitMap.ToInternal(valueM, MetadataKind.Length));
        }

        /// <summary>Mueve el ejemplar para que su centro en planta quede en (x, y) y su cara inferior en la cota base.</summary>
        private void AlignToPlan(FamilyInstance fi, InstancePlan inst)
        {
            BoundingBoxXYZ box = fi.get_BoundingBox(null);
            if (box == null)
            {
                _report.AddWarning($"{inst.Mark}: sin caja envolvente; no se ajustó la posición.");
                return;
            }

            XYZ center = (box.Min + box.Max) * 0.5;
            var delta = new XYZ(
                ToFt(inst.XM) - center.X,
                ToFt(inst.YM) - center.Y,
                ToFt(inst.BaseElevationM) - box.Min.Z);

            if (delta.GetLength() > Epsilon)
                ElementTransformUtils.MoveElement(_doc, fi.Id, delta);
        }

        private void Rotate(FamilyInstance fi, double degrees)
        {
            BoundingBoxXYZ box = fi.get_BoundingBox(null);
            if (box == null) return;

            XYZ center = (box.Min + box.Max) * 0.5;
            Line axis = Line.CreateBound(center, center + XYZ.BasisZ);
            ElementTransformUtils.RotateElement(_doc, fi.Id, axis, degrees * Math.PI / 180.0);
        }

        private void SetInstanceMetadata(FamilyInstance fi, InstancePlan inst)
        {
            foreach (MetadataValue value in inst.Metadata)
            {
                if (!value.HasValue) continue;

                Parameter p = fi.LookupParameter(value.Field.Name);
                if (p == null)
                {
                    _report.AddWarning($"{inst.Mark}: no existe el parámetro de ejemplar '{value.Field.Name}'.");
                    continue;
                }

                try
                {
                    if (value.Field.Kind == MetadataKind.Text)
                        p.Set(value.Text);
                    else
                        p.Set(RevitUnitMap.ToInternal(value.Number.Value, value.Field.Kind));
                }
                catch (Exception ex)
                {
                    _report.AddWarning($"{inst.Mark}: no se pudo escribir '{value.Field.Name}' ({ex.Message}).");
                }
            }
        }

        private static double ToFt(double meters) => RevitUnitMap.ToInternal(meters, MetadataKind.Length);
    }
}
