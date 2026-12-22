using System;
using Autodesk.Revit.DB;
using FoundationDetail.Core;

namespace FoundationDetail.Revit.Families
{
    /// <summary>Traduce los tipos de metadato del núcleo a especificaciones y unidades de Revit.</summary>
    internal static class RevitUnitMap
    {
        public static ForgeTypeId SpecFor(MetadataKind kind)
        {
            switch (kind)
            {
                case MetadataKind.Text: return SpecTypeId.String.Text;
                case MetadataKind.Ratio: return SpecTypeId.Number;
                case MetadataKind.Length:
                case MetadataKind.LengthMm: return SpecTypeId.Length;
                case MetadataKind.Force: return SpecTypeId.Force;
                case MetadataKind.Stress: return SpecTypeId.Stress;
                case MetadataKind.UnitWeight: return SpecTypeId.UnitWeight;
                case MetadataKind.Angle: return SpecTypeId.Angle;
                default: throw new ArgumentOutOfRangeException(nameof(kind), kind, null);
            }
        }

        /// <summary>Convierte un valor en las unidades del JSON (m, kN, kPa...) a unidades internas de Revit.</summary>
        public static double ToInternal(double value, MetadataKind kind)
        {
            ForgeTypeId unit = UnitFor(kind);
            return unit is null ? value : UnitUtils.ConvertToInternalUnits(value, unit);
        }

        private static ForgeTypeId UnitFor(MetadataKind kind)
        {
            switch (kind)
            {
                case MetadataKind.Length: return UnitTypeId.Meters;
                case MetadataKind.LengthMm: return UnitTypeId.Millimeters;
                case MetadataKind.Force: return UnitTypeId.Kilonewtons;
                case MetadataKind.Stress: return UnitTypeId.Kilopascals;
                case MetadataKind.UnitWeight: return UnitTypeId.KilonewtonsPerCubicMeter;
                case MetadataKind.Angle: return UnitTypeId.Degrees;
                default: return null;
            }
        }
    }
}
