using System.Text.Json;
using System.Text.Json.Serialization;

namespace FoundationDetail.Core;

// Modelo del JSON exportado por FoundationAPP (schema "foundationapp.revit" 2.x).
// Solo se mapean los campos que usa el add-in; el resto del JSON se ignora.

public sealed class FoundationDocument
{
    [JsonPropertyName("schema")] public SchemaInfo? Schema { get; set; }
    [JsonPropertyName("generated_at")] public string? GeneratedAt { get; set; }
    [JsonPropertyName("project")] public ProjectInfo? Project { get; set; }
    [JsonPropertyName("units")] public UnitsInfo? Units { get; set; }
    [JsonPropertyName("analysis")] public AnalysisInfo? Analysis { get; set; }
    [JsonPropertyName("levels")] public List<LevelInfo> Levels { get; set; } = new();
    [JsonPropertyName("soil")] public SoilInfo? Soil { get; set; }
    [JsonPropertyName("supports")] public List<SupportInfo> Supports { get; set; } = new();
    [JsonPropertyName("families")] public List<FamilyInfo> Families { get; set; } = new();
    [JsonPropertyName("instances")] public List<InstanceInfo> Instances { get; set; } = new();
    [JsonPropertyName("audit")] public AuditSummary? Audit { get; set; }
}

public sealed class SchemaInfo
{
    [JsonPropertyName("name")] public string? Name { get; set; }
    [JsonPropertyName("version")] public string? Version { get; set; }
}

public sealed class ProjectInfo
{
    [JsonPropertyName("name")] public string? Name { get; set; }
    [JsonPropertyName("input_fingerprint")] public string? InputFingerprint { get; set; }
}

public sealed class UnitsInfo
{
    [JsonPropertyName("length")] public string? Length { get; set; }
    [JsonPropertyName("force")] public string? Force { get; set; }
    [JsonPropertyName("stress")] public string? Stress { get; set; }
}

public sealed class AnalysisInfo
{
    [JsonPropertyName("analysis_mode")] public string? AnalysisMode { get; set; }
    [JsonPropertyName("bearing_method")] public string? BearingMethod { get; set; }
    [JsonPropertyName("FS")] public double? FS { get; set; }
    [JsonPropertyName("footing_thickness_m")] public double? FootingThicknessM { get; set; }
    [JsonPropertyName("footing_type")] public string? FootingType { get; set; }
    [JsonPropertyName("default_Df_m")] public double? DefaultDfM { get; set; }
}

public sealed class LevelInfo
{
    [JsonPropertyName("name")] public string? Name { get; set; }
    [JsonPropertyName("elevation_m")] public double ElevationM { get; set; }
}

public sealed class SoilInfo
{
    [JsonPropertyName("water_table_depth_m")] public double? WaterTableDepthM { get; set; }
    [JsonPropertyName("layers")] public List<SoilLayerInfo> Layers { get; set; } = new();
}

public sealed class SoilLayerInfo
{
    [JsonPropertyName("index")] public int Index { get; set; }
    [JsonPropertyName("name")] public string? Name { get; set; }
    [JsonPropertyName("soil_type")] public string? SoilType { get; set; }
    [JsonPropertyName("z_top_m")] public double ZTopM { get; set; }
    [JsonPropertyName("z_bot_m")] public double ZBotM { get; set; }
    [JsonPropertyName("gamma_kN_m3")] public double? GammaKNm3 { get; set; }
}

public sealed class SupportInfo
{
    [JsonPropertyName("id")] public string? Id { get; set; }
    [JsonPropertyName("name")] public string? Name { get; set; }
    [JsonPropertyName("x_m")] public double XM { get; set; }
    [JsonPropertyName("y_m")] public double YM { get; set; }
    [JsonPropertyName("Pu_kN")] public double? PuKN { get; set; }
    [JsonPropertyName("status")] public string? Status { get; set; }
}

public sealed class FamilyInfo
{
    [JsonPropertyName("key")] public string? Key { get; set; }
    [JsonPropertyName("revit_category")] public string? RevitCategory { get; set; }
    [JsonPropertyName("family_name_hint")] public string? FamilyNameHint { get; set; }
    [JsonPropertyName("types")] public List<FamilyTypeInfo> Types { get; set; } = new();
}

public sealed class FamilyTypeInfo
{
    [JsonPropertyName("name")] public string? Name { get; set; }
    [JsonPropertyName("type_label")] public string? TypeLabel { get; set; }
    [JsonPropertyName("parameters")] public TypeParametersInfo? Parameters { get; set; }
    [JsonPropertyName("instance_ids")] public List<string> InstanceIds { get; set; } = new();
}

public sealed class TypeParametersInfo
{
    [JsonPropertyName("width_B_m")] public double? WidthBM { get; set; }
    [JsonPropertyName("length_L_m")] public double? LengthLM { get; set; }
    [JsonPropertyName("thickness_m")] public double? ThicknessM { get; set; }
    [JsonPropertyName("shape")] public string? Shape { get; set; }
}

public sealed class InstanceInfo
{
    [JsonPropertyName("id")] public string? Id { get; set; }
    [JsonPropertyName("name")] public string? Name { get; set; }
    [JsonPropertyName("family")] public string? Family { get; set; }
    [JsonPropertyName("type")] public string? Type { get; set; }
    [JsonPropertyName("placement")] public PlacementInfo? Placement { get; set; }
    [JsonPropertyName("instance_parameters")] public InstanceParametersInfo? InstanceParameters { get; set; }
    [JsonPropertyName("analysis")] public InstanceAnalysisInfo? Analysis { get; set; }
    [JsonPropertyName("geotechnical")] public GeotechnicalInfo? Geotechnical { get; set; }
    [JsonPropertyName("audit")] public ItemAuditInfo? Audit { get; set; }
}

public sealed class PlacementInfo
{
    [JsonPropertyName("x_m")] public double XM { get; set; }
    [JsonPropertyName("y_m")] public double YM { get; set; }
    [JsonPropertyName("rotation_deg")] public double RotationDeg { get; set; }
    [JsonPropertyName("level")] public string? Level { get; set; }
    [JsonPropertyName("offset_m")] public double? OffsetM { get; set; }
    [JsonPropertyName("base_elevation_m")] public double? BaseElevationM { get; set; }
    [JsonPropertyName("top_elevation_m")] public double? TopElevationM { get; set; }
}

public sealed class InstanceParametersInfo
{
    [JsonPropertyName("Df_m")] public double? DfM { get; set; }
    [JsonPropertyName("Df_source")] public string? DfSource { get; set; }
    [JsonPropertyName("P_service_kN")] public double? PServiceKN { get; set; }
    [JsonPropertyName("self_weight_kN")] public double? SelfWeightKN { get; set; }
    [JsonPropertyName("soil_over_footing_kN")] public double? SoilOverFootingKN { get; set; }
    [JsonPropertyName("total_load_kN")] public double? TotalLoadKN { get; set; }
}

public sealed class InstanceAnalysisInfo
{
    [JsonPropertyName("bearing")] public BearingInfo? Bearing { get; set; }
    [JsonPropertyName("settlement")] public SettlementInfo? Settlement { get; set; }
}

public sealed class BearingInfo
{
    [JsonPropertyName("method")] public string? Method { get; set; }
    [JsonPropertyName("analysis_mode")] public string? AnalysisMode { get; set; }
    [JsonPropertyName("FS")] public double? FS { get; set; }
    [JsonPropertyName("qa_kPa")] public double? QaKPa { get; set; }
    [JsonPropertyName("q_applied_kPa")] public double? QAppliedKPa { get; set; }
    [JsonPropertyName("utilization")] public double? Utilization { get; set; }
    [JsonPropertyName("status")] public string? Status { get; set; }
    [JsonPropertyName("terzaghi")] public MethodDetailInfo? Terzaghi { get; set; }
    [JsonPropertyName("meyerhof")] public MethodDetailInfo? Meyerhof { get; set; }
}

/// <summary>
/// Detalle de un método de capacidad portante. Terzaghi y Meyerhof usan campos distintos
/// (Terzaghi: sc/sq/sg; Meyerhof: Fcs…Fgi y beta_deg); los que no aplican vienen sin valor.
/// </summary>
public sealed class MethodDetailInfo
{
    [JsonPropertyName("method")] public string? Method { get; set; }
    [JsonPropertyName("qu")] public double? Qu { get; set; }
    [JsonPropertyName("qnet")] public double? Qnet { get; set; }
    [JsonPropertyName("qa")] public double? Qa { get; set; }
    [JsonPropertyName("Nc")] public double? Nc { get; set; }
    [JsonPropertyName("Nq")] public double? Nq { get; set; }
    [JsonPropertyName("Ng")] public double? Ng { get; set; }
    [JsonPropertyName("sc")] public double? ShapeC { get; set; }
    [JsonPropertyName("sq")] public double? ShapeQ { get; set; }
    [JsonPropertyName("sg")] public double? ShapeG { get; set; }
    [JsonPropertyName("Fcs")] public double? MeyerhofShapeC { get; set; }
    [JsonPropertyName("Fqs")] public double? MeyerhofShapeQ { get; set; }
    [JsonPropertyName("Fgs")] public double? MeyerhofShapeG { get; set; }
    [JsonPropertyName("Fcd")] public double? DepthC { get; set; }
    [JsonPropertyName("Fqd")] public double? DepthQ { get; set; }
    [JsonPropertyName("Fgd")] public double? DepthG { get; set; }
    [JsonPropertyName("Fci")] public double? InclinationC { get; set; }
    [JsonPropertyName("Fqi")] public double? InclinationQ { get; set; }
    [JsonPropertyName("Fgi")] public double? InclinationG { get; set; }
    [JsonPropertyName("q_sobrecar")] public double? Surcharge { get; set; }
    [JsonPropertyName("gamma_bar")] public double? GammaBar { get; set; }
    [JsonPropertyName("wt_case")] public double? WaterCase { get; set; }
    [JsonPropertyName("wt_desc")] public string? WaterDescription { get; set; }
    [JsonPropertyName("beta_deg")] public double? LoadAngle { get; set; }
}

public sealed class SettlementInfo
{
    [JsonPropertyName("elastic_mm")] public double? ElasticMm { get; set; }
    [JsonPropertyName("elastic_status")] public string? ElasticStatus { get; set; }
    [JsonPropertyName("consolidation_mm")] public double? ConsolidationMm { get; set; }
    [JsonPropertyName("total_mm")] public double? TotalMm { get; set; }
    [JsonPropertyName("total_status")] public string? TotalStatus { get; set; }
    [JsonPropertyName("z_inf_m")] public double? ZInfM { get; set; }
}

public sealed class GeotechnicalInfo
{
    [JsonPropertyName("soil_at_base")] public SoilAtBaseInfo? SoilAtBase { get; set; }
    [JsonPropertyName("stress_at_base")] public StressAtBaseInfo? StressAtBase { get; set; }
}

public sealed class SoilAtBaseInfo
{
    [JsonPropertyName("layer_index")] public int? LayerIndex { get; set; }
    [JsonPropertyName("name")] public string? Name { get; set; }
    [JsonPropertyName("soil_type")] public string? SoilType { get; set; }
    [JsonPropertyName("gamma_kN_m3")] public double? GammaKNm3 { get; set; }
    [JsonPropertyName("phi_used_deg")] public double? PhiUsedDeg { get; set; }
    [JsonPropertyName("c_used_kPa")] public double? CUsedKPa { get; set; }
}

public sealed class StressAtBaseInfo
{
    [JsonPropertyName("sigma_v_total_kPa")] public double? SigmaVTotalKPa { get; set; }
    [JsonPropertyName("sigma_v_effective_kPa")] public double? SigmaVEffectiveKPa { get; set; }
}

public sealed class ItemAuditInfo
{
    [JsonPropertyName("status")] public string? Status { get; set; }
    [JsonPropertyName("issues")] public List<AuditIssueInfo> Issues { get; set; } = new();
}

public sealed class AuditSummary
{
    [JsonPropertyName("status")] public string? Status { get; set; }
    [JsonPropertyName("issues")] public List<AuditIssueInfo> Issues { get; set; } = new();
}

/// <summary>Aviso de auditoría de CimentApp: severity (error, warning, info), code, instance y message.</summary>
public sealed class AuditIssueInfo
{
    [JsonPropertyName("severity")] public string? Severity { get; set; }
    [JsonPropertyName("code")] public string? Code { get; set; }
    [JsonPropertyName("instance")] public string? Instance { get; set; }
    [JsonPropertyName("message")] public string? Message { get; set; }
}
