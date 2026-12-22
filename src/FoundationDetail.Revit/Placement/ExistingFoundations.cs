using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using FoundationDetail.Core;

namespace FoundationDetail.Revit.Placement
{
    /// <summary>Localiza las zapatas que ya colocó el add-in y lee la huella del JSON con el que se importaron.</summary>
    internal static class ExistingFoundations
    {
        public static IList<FamilyInstance> Find(Document doc, FoundationPlan plan)
        {
            var familyNames = new HashSet<string>(plan.Families.Select(f => f.FamilyName), StringComparer.OrdinalIgnoreCase);

            return new FilteredElementCollector(doc)
                .OfClass(typeof(FamilyInstance))
                .Cast<FamilyInstance>()
                .Where(fi => fi.Symbol != null && familyNames.Contains(fi.Symbol.FamilyName))
                .ToList();
        }

        public static string FingerprintOf(FamilyInstance instance)
        {
            return instance.LookupParameter(GeoMetadata.SourceFingerprint.Name)?.AsString();
        }
    }
}
