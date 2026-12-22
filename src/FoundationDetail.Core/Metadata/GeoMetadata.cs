namespace FoundationDetail.Core;

/// <summary>Tipo de magnitud de un metadato. Revit lo traduce a una especificación y unidad.</summary>
public enum MetadataKind
{
    Text,
    Ratio,
    Length,
    LengthMm,
    Force,
    Stress,
    UnitWeight,
    Angle,
}

/// <summary>Definición de un parámetro de Revit (nombre estable).</summary>
public sealed record MetadataField(string Name, MetadataKind Kind, string Description)
{
    public string UnitLabel => Kind switch
    {
        MetadataKind.Length => "m",
        MetadataKind.LengthMm => "mm",
        MetadataKind.Force => "kN",
        MetadataKind.Stress => "kPa",
        MetadataKind.UnitWeight => "kN/m³",
        MetadataKind.Angle => "°",
        _ => string.Empty,
    };
}

/// <summary>Valor de un metadato. Para magnitudes numéricas usa <see cref="Number"/>; para texto, <see cref="Text"/>.</summary>
public sealed record MetadataValue(MetadataField Field, double? Number, string? Text)
{
    public bool HasValue => Field.Kind == MetadataKind.Text
        ? !string.IsNullOrWhiteSpace(Text)
        : Number.HasValue;
}

/// <summary>
/// Parámetros que el add-in escribe en Revit y su valor desde el JSON.
/// Revit muestra los parámetros ordenados por nombre dentro de cada grupo, y la API no permite fijar otro orden.
/// Por eso el prefijo numérico fija la secuencia de secciones:
/// 01 cimentación, 02 cargas (entrada), 03 capacidad de carga, 04 Meyerhof, 05 Terzaghi,
/// 06 asentamientos, 07 verificaciones.
/// Los nombres van completos y, cuando existe, el símbolo entre paréntesis al final.
/// Tipo = suelo y método de análisis. Ejemplar = datos de cada zapata.
/// </summary>
public static class GeoMetadata
{
    // ---- Parámetros de tipo ----
    // 01 Soil
    public static readonly MetadataField SoilName = new("01 Soil Name", MetadataKind.Text, "Soil layer at the founding level");
    public static readonly MetadataField SoilType = new("01 Soil Type", MetadataKind.Text, "Soil type at the founding level");
    public static readonly MetadataField SoilUnitWeight = new("01 Soil Unit Weight (γ)", MetadataKind.UnitWeight, "Unit weight of the soil at the founding level");
    public static readonly MetadataField SoilFrictionAngle = new("01 Soil Friction Angle (φ)", MetadataKind.Angle, "Friction angle used");
    public static readonly MetadataField SoilCohesion = new("01 Soil Cohesion (c)", MetadataKind.Stress, "Cohesion used");

    // 02 Analysis
    public static readonly MetadataField FootingType = new("02 Analysis Footing Type", MetadataKind.Text, "Footing type in the analysis");
    public static readonly MetadataField BearingMethod = new("02 Analysis Method", MetadataKind.Text, "Bearing capacity method");
    public static readonly MetadataField AnalysisMode = new("02 Analysis Mode", MetadataKind.Text, "Analysis mode (drained / undrained)");
    public static readonly MetadataField SafetyFactor = new("02 Analysis Safety Factor (FS)", MetadataKind.Ratio, "Safety factor");

    // ---- Parámetros de ejemplar ----
    // 01 Foundation (entrada)
    public static readonly MetadataField Depth = new("01 Foundation Depth (Df)", MetadataKind.Length, "Foundation depth (Df)");
    public static readonly MetadataField DepthSource = new("01 Foundation Depth Source", MetadataKind.Text, "Source of the depth (global / instance)");

    // 02 Loads (entrada)
    public static readonly MetadataField ServiceLoad = new("02 Service Load (P)", MetadataKind.Force, "Unfactored service load");
    public static readonly MetadataField SelfWeight = new("02 Foundation Self Weight", MetadataKind.Force, "Self weight of the foundation");
    public static readonly MetadataField SoilWeight = new("02 Soil Weight Over Foundation", MetadataKind.Force, "Weight of soil over the foundation");
    public static readonly MetadataField TotalLoad = new("02 Total Load", MetadataKind.Force, "Total load at the base");

    // 03 Bearing capacity (resumen y datos comunes a los dos métodos)
    public static readonly MetadataField AllowableCapacity = new("03 Allowable Bearing Capacity (qa)", MetadataKind.Stress, "Allowable bearing capacity (qa)");
    public static readonly MetadataField AppliedPressure = new("03 Applied Pressure (q_app)", MetadataKind.Stress, "Applied pressure at the base");
    public static readonly MetadataField Utilization = new("03 Utilization", MetadataKind.Ratio, "Applied pressure divided by allowable capacity");
    public static readonly MetadataField VerticalStress = new("03 Vertical Stress At Base (σv)", MetadataKind.Stress, "Total vertical stress at the base");
    public static readonly MetadataField SurchargeAtBase = new("03 Surcharge At Base (q)", MetadataKind.Stress, "Surcharge at the base level (q)");
    public static readonly MetadataField UnitWeightAtBase = new("03 Unit Weight At Base (γ')", MetadataKind.UnitWeight, "Soil unit weight used in the bearing formula (gamma')");
    public static readonly MetadataField GroundwaterCase = new("03 Groundwater Case", MetadataKind.Ratio, "Groundwater case (wt_case)");
    public static readonly MetadataField GroundwaterCondition = new("03 Groundwater Condition", MetadataKind.Text, "Groundwater condition");

    // 04 Meyerhof
    public static readonly MetadataField MeyerhofUltimate = new("04 Meyerhof Ultimate Bearing Capacity (qu)", MetadataKind.Stress, "Meyerhof ultimate bearing capacity (qu)");
    public static readonly MetadataField MeyerhofNet = new("04 Meyerhof Net Bearing Capacity (qnet)", MetadataKind.Stress, "Meyerhof net bearing capacity (qnet)");
    public static readonly MetadataField MeyerhofAllowable = new("04 Meyerhof Allowable Bearing Capacity (qa)", MetadataKind.Stress, "Meyerhof allowable bearing capacity (qa)");
    public static readonly MetadataField MeyerhofNc = new("04 Meyerhof Cohesion Bearing Factor (Nc)", MetadataKind.Ratio, "Meyerhof bearing capacity factor for cohesion (Nc)");
    public static readonly MetadataField MeyerhofNq = new("04 Meyerhof Surcharge Bearing Factor (Nq)", MetadataKind.Ratio, "Meyerhof bearing capacity factor for surcharge (Nq)");
    public static readonly MetadataField MeyerhofNg = new("04 Meyerhof Unit Weight Bearing Factor (Nγ)", MetadataKind.Ratio, "Meyerhof bearing capacity factor for unit weight (Ng)");
    public static readonly MetadataField MeyerhofShapeC = new("04 Meyerhof Cohesion Shape Factor (Fcs)", MetadataKind.Ratio, "Meyerhof shape factor for cohesion (Fcs)");
    public static readonly MetadataField MeyerhofShapeQ = new("04 Meyerhof Surcharge Shape Factor (Fqs)", MetadataKind.Ratio, "Meyerhof shape factor for surcharge (Fqs)");
    public static readonly MetadataField MeyerhofShapeG = new("04 Meyerhof Unit Weight Shape Factor (Fγs)", MetadataKind.Ratio, "Meyerhof shape factor for unit weight (Fgs)");
    public static readonly MetadataField MeyerhofDepthC = new("04 Meyerhof Cohesion Depth Factor (Fcd)", MetadataKind.Ratio, "Meyerhof depth factor for cohesion (Fcd)");
    public static readonly MetadataField MeyerhofDepthQ = new("04 Meyerhof Surcharge Depth Factor (Fqd)", MetadataKind.Ratio, "Meyerhof depth factor for surcharge (Fqd)");
    public static readonly MetadataField MeyerhofDepthG = new("04 Meyerhof Unit Weight Depth Factor (Fγd)", MetadataKind.Ratio, "Meyerhof depth factor for unit weight (Fgd)");
    public static readonly MetadataField MeyerhofInclinationC = new("04 Meyerhof Cohesion Inclination Factor (Fci)", MetadataKind.Ratio, "Meyerhof inclination factor for cohesion (Fci)");
    public static readonly MetadataField MeyerhofInclinationQ = new("04 Meyerhof Surcharge Inclination Factor (Fqi)", MetadataKind.Ratio, "Meyerhof inclination factor for surcharge (Fqi)");
    public static readonly MetadataField MeyerhofInclinationG = new("04 Meyerhof Unit Weight Inclination Factor (Fγi)", MetadataKind.Ratio, "Meyerhof inclination factor for unit weight (Fgi)");
    public static readonly MetadataField MeyerhofLoadAngle = new("04 Meyerhof Load Inclination Angle (β)", MetadataKind.Angle, "Load inclination from the vertical (beta)");

    // 05 Terzaghi
    public static readonly MetadataField TerzaghiUltimate = new("05 Terzaghi Ultimate Bearing Capacity (qu)", MetadataKind.Stress, "Terzaghi ultimate bearing capacity (qu)");
    public static readonly MetadataField TerzaghiNet = new("05 Terzaghi Net Bearing Capacity (qnet)", MetadataKind.Stress, "Terzaghi net bearing capacity (qnet)");
    public static readonly MetadataField TerzaghiAllowable = new("05 Terzaghi Allowable Bearing Capacity (qa)", MetadataKind.Stress, "Terzaghi allowable bearing capacity (qa)");
    public static readonly MetadataField TerzaghiNc = new("05 Terzaghi Cohesion Bearing Factor (Nc)", MetadataKind.Ratio, "Terzaghi bearing capacity factor for cohesion (Nc)");
    public static readonly MetadataField TerzaghiNq = new("05 Terzaghi Surcharge Bearing Factor (Nq)", MetadataKind.Ratio, "Terzaghi bearing capacity factor for surcharge (Nq)");
    public static readonly MetadataField TerzaghiNg = new("05 Terzaghi Unit Weight Bearing Factor (Nγ)", MetadataKind.Ratio, "Terzaghi bearing capacity factor for unit weight (Ng)");
    public static readonly MetadataField TerzaghiShapeC = new("05 Terzaghi Cohesion Shape Factor (sc)", MetadataKind.Ratio, "Terzaghi shape factor for cohesion (sc)");
    public static readonly MetadataField TerzaghiShapeQ = new("05 Terzaghi Surcharge Shape Factor (sq)", MetadataKind.Ratio, "Terzaghi shape factor for surcharge (sq)");
    public static readonly MetadataField TerzaghiShapeG = new("05 Terzaghi Unit Weight Shape Factor (sγ)", MetadataKind.Ratio, "Terzaghi shape factor for unit weight (sg)");

    // 06 Settlement
    public static readonly MetadataField ElasticSettlement = new("06 Elastic Settlement (Se)", MetadataKind.LengthMm, "Elastic settlement (Se)");
    public static readonly MetadataField ConsolidationSettlement = new("06 Consolidation Settlement (Sc)", MetadataKind.LengthMm, "Consolidation settlement (Sc)");
    public static readonly MetadataField InfluenceDepth = new("06 Influence Depth (z_inf)", MetadataKind.Length, "Depth of the settlement influence zone (z_inf)");
    public static readonly MetadataField TotalSettlement = new("06 Total Settlement (St)", MetadataKind.LengthMm, "Total settlement (St)");

    // 07 Checks (al final)
    public static readonly MetadataField AuditCheck = new("07 Check Audit", MetadataKind.Text, "Audit status of the instance");
    public static readonly MetadataField CapacityCheck = new("07 Check Capacity", MetadataKind.Text, "Bearing capacity check");
    public static readonly MetadataField SettlementCheck = new("07 Check Settlement", MetadataKind.Text, "Settlement check");
    public static readonly MetadataField SourceFingerprint = new("07 Check Source Fingerprint", MetadataKind.Text, "Fingerprint (input_fingerprint) of the JSON used for this import");

    public static readonly IReadOnlyList<MetadataField> TypeFields = new[]
    {
        SoilName, SoilType, SoilUnitWeight, SoilFrictionAngle, SoilCohesion,
        FootingType, BearingMethod, AnalysisMode, SafetyFactor,
    };

    /// <summary>En el mismo orden que devuelve <see cref="ForInstance"/>.</summary>
    public static readonly IReadOnlyList<MetadataField> InstanceFields = new[]
    {
        Depth, DepthSource,
        ServiceLoad, SelfWeight, SoilWeight, TotalLoad,
        AllowableCapacity, AppliedPressure, Utilization, VerticalStress,
        SurchargeAtBase, UnitWeightAtBase, GroundwaterCase, GroundwaterCondition,
        MeyerhofUltimate, MeyerhofNet, MeyerhofAllowable, MeyerhofNc, MeyerhofNq, MeyerhofNg,
        MeyerhofShapeC, MeyerhofShapeQ, MeyerhofShapeG,
        MeyerhofDepthC, MeyerhofDepthQ, MeyerhofDepthG,
        MeyerhofInclinationC, MeyerhofInclinationQ, MeyerhofInclinationG, MeyerhofLoadAngle,
        TerzaghiUltimate, TerzaghiNet, TerzaghiAllowable, TerzaghiNc, TerzaghiNq, TerzaghiNg,
        TerzaghiShapeC, TerzaghiShapeQ, TerzaghiShapeG,
        ElasticSettlement, ConsolidationSettlement, InfluenceDepth, TotalSettlement,
        AuditCheck, CapacityCheck, SettlementCheck, SourceFingerprint,
    };

    /// <summary>
    /// Parámetros de tipo. Se toman de la primera instancia del tipo (o del análisis global).
    /// </summary>
    public static IReadOnlyList<MetadataValue> ForType(FoundationDocument doc, InstanceInfo? sample)
    {
        var soil = sample?.Geotechnical?.SoilAtBase;
        var bearing = sample?.Analysis?.Bearing;

        return new[]
        {
            Txt(SoilName, soil?.Name),
            Txt(SoilType, soil?.SoilType),
            Num(SoilUnitWeight, soil?.GammaKNm3),
            Num(SoilFrictionAngle, soil?.PhiUsedDeg),
            Num(SoilCohesion, soil?.CUsedKPa),
            Txt(FootingType, doc.Analysis?.FootingType),
            Txt(BearingMethod, bearing?.Method ?? doc.Analysis?.BearingMethod),
            Txt(AnalysisMode, bearing?.AnalysisMode ?? doc.Analysis?.AnalysisMode),
            Num(SafetyFactor, doc.Analysis?.FS ?? bearing?.FS),
        };
    }

    /// <summary>Parámetros de cada zapata, en el mismo orden que <see cref="InstanceFields"/>.</summary>
    public static IReadOnlyList<MetadataValue> ForInstance(InstanceInfo inst, string? sourceFingerprint)
    {
        var ip = inst.InstanceParameters;
        var bearing = inst.Analysis?.Bearing;
        var settlement = inst.Analysis?.Settlement;
        var meyerhof = bearing?.Meyerhof;
        var terzaghi = bearing?.Terzaghi;

        // Surcharge, unit weight y condición de agua son iguales en ambos métodos: se toman del método usado.
        MethodDetailInfo? primary = string.Equals(bearing?.Method, "Terzaghi", StringComparison.OrdinalIgnoreCase)
            ? terzaghi
            : meyerhof;
        primary ??= meyerhof ?? terzaghi;

        return new[]
        {
            Num(Depth, ip?.DfM),
            Txt(DepthSource, ip?.DfSource),
            Num(ServiceLoad, ip?.PServiceKN),
            Num(SelfWeight, ip?.SelfWeightKN),
            Num(SoilWeight, ip?.SoilOverFootingKN),
            Num(TotalLoad, ip?.TotalLoadKN),
            Num(AllowableCapacity, bearing?.QaKPa),
            Num(AppliedPressure, bearing?.QAppliedKPa),
            Num(Utilization, bearing?.Utilization),
            Num(VerticalStress, inst.Geotechnical?.StressAtBase?.SigmaVTotalKPa),
            Num(SurchargeAtBase, primary?.Surcharge),
            Num(UnitWeightAtBase, primary?.GammaBar),
            Num(GroundwaterCase, primary?.WaterCase),
            Txt(GroundwaterCondition, primary?.WaterDescription),
            Num(MeyerhofUltimate, meyerhof?.Qu),
            Num(MeyerhofNet, meyerhof?.Qnet),
            Num(MeyerhofAllowable, meyerhof?.Qa),
            Num(MeyerhofNc, meyerhof?.Nc),
            Num(MeyerhofNq, meyerhof?.Nq),
            Num(MeyerhofNg, meyerhof?.Ng),
            Num(MeyerhofShapeC, meyerhof?.MeyerhofShapeC),
            Num(MeyerhofShapeQ, meyerhof?.MeyerhofShapeQ),
            Num(MeyerhofShapeG, meyerhof?.MeyerhofShapeG),
            Num(MeyerhofDepthC, meyerhof?.DepthC),
            Num(MeyerhofDepthQ, meyerhof?.DepthQ),
            Num(MeyerhofDepthG, meyerhof?.DepthG),
            Num(MeyerhofInclinationC, meyerhof?.InclinationC),
            Num(MeyerhofInclinationQ, meyerhof?.InclinationQ),
            Num(MeyerhofInclinationG, meyerhof?.InclinationG),
            Num(MeyerhofLoadAngle, meyerhof?.LoadAngle),
            Num(TerzaghiUltimate, terzaghi?.Qu),
            Num(TerzaghiNet, terzaghi?.Qnet),
            Num(TerzaghiAllowable, terzaghi?.Qa),
            Num(TerzaghiNc, terzaghi?.Nc),
            Num(TerzaghiNq, terzaghi?.Nq),
            Num(TerzaghiNg, terzaghi?.Ng),
            Num(TerzaghiShapeC, terzaghi?.ShapeC),
            Num(TerzaghiShapeQ, terzaghi?.ShapeQ),
            Num(TerzaghiShapeG, terzaghi?.ShapeG),
            Num(ElasticSettlement, settlement?.ElasticMm),
            Num(ConsolidationSettlement, settlement?.ConsolidationMm),
            Num(InfluenceDepth, settlement?.ZInfM),
            Num(TotalSettlement, settlement?.TotalMm),
            Txt(AuditCheck, inst.Audit?.Status),
            Txt(CapacityCheck, bearing?.Status),
            Txt(SettlementCheck, settlement?.TotalStatus ?? settlement?.ElasticStatus),
            Txt(SourceFingerprint, sourceFingerprint),
        };
    }

    private static MetadataValue Num(MetadataField field, double? value) => new(field, value, null);

    private static MetadataValue Txt(MetadataField field, string? value) => new(field, null, value);
}
