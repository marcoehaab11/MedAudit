using DentalClinic.Domain.Common;

namespace DentalClinic.Domain.Dental;

public sealed class DentalFinding : TenantOwnedEntity
{
    private readonly List<DentalFindingSurface> surfaces = [];
    private DentalFinding() { }

    internal DentalFinding(Guid tenantId, Guid examinationId, Guid patientId, int toothNumber,
        DentalFindingType type, IEnumerable<ToothSurface> selectedSurfaces, string? notes,
        Guid createdBy, DateTimeOffset createdAt, int? cariesClass = null)
    {
        TenantId = tenantId; ExaminationId = examinationId; PatientId = patientId;
        ToothNumber = PermanentToothCatalog.Get(toothNumber).Number;
        ToothId = PermanentToothCatalog.Get(toothNumber).Id;
        Apply(type, selectedSurfaces, notes, cariesClass);
        CreatedBy = createdBy; CreatedAt = createdAt; UpdatedAt = createdAt;
    }

    public Guid ExaminationId { get; private set; }
    public Guid PatientId { get; private set; }
    public Guid ToothId { get; private set; }
    public int ToothNumber { get; private set; }
    public DentalFindingType FindingType { get; private set; }
    public int? CariesClass { get; private set; }
    public string? Notes { get; private set; }
    public Guid CreatedBy { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public IReadOnlyCollection<DentalFindingSurface> Surfaces => surfaces;

    internal void Update(DentalFindingType type, IEnumerable<ToothSurface> selectedSurfaces,
        string? notes, DateTimeOffset updatedAt, int? cariesClass = null)
    { Apply(type, selectedSurfaces, notes, cariesClass); UpdatedAt = updatedAt; }

    private void Apply(DentalFindingType type, IEnumerable<ToothSurface> selectedSurfaces, string? notes, int? cariesClass)
    {
        if (!Enum.IsDefined(type)) throw new ArgumentOutOfRangeException(nameof(type));
        if (cariesClass is < 1 or > 6) throw new ArgumentOutOfRangeException(nameof(cariesClass));
        if (cariesClass.HasValue && type != DentalFindingType.Caries)
            throw new ArgumentException("Caries classification is only valid for caries.", nameof(cariesClass));
        CariesClass = cariesClass;
        FindingType = type; Notes = DentalText.Optional(notes, nameof(notes), 2000);
        surfaces.Clear();
        foreach (var surface in DentalRules.ValidateSurfaces(selectedSurfaces))
            surfaces.Add(new DentalFindingSurface(TenantId, Id, surface));
    }
}

public sealed class DentalFindingSurface : TenantOwnedEntity
{
    private DentalFindingSurface() { }
    internal DentalFindingSurface(Guid tenantId, Guid findingId, ToothSurface surface)
    { TenantId = tenantId; FindingId = findingId; Surface = surface; }
    public Guid FindingId { get; private set; }
    public ToothSurface Surface { get; private set; }
}

public sealed class DentalProcedure : TenantOwnedEntity
{
    private readonly List<DentalProcedureSurface> surfaces = [];
    private DentalProcedure() { }
    internal DentalProcedure(Guid tenantId, Guid examinationId, Guid patientId, int toothNumber,
        DentalProcedureType type, IEnumerable<ToothSurface> selectedSurfaces, string? notes,
        Guid createdBy, DateTimeOffset createdAt)
    {
        TenantId = tenantId; ExaminationId = examinationId; PatientId = patientId;
        ToothNumber = PermanentToothCatalog.Get(toothNumber).Number;
        ToothId = PermanentToothCatalog.Get(toothNumber).Id;
        Apply(type, selectedSurfaces, notes);
        CreatedBy = createdBy; CreatedAt = createdAt; UpdatedAt = createdAt;
    }
    public Guid ExaminationId { get; private set; }
    public Guid PatientId { get; private set; }
    public Guid ToothId { get; private set; }
    public int ToothNumber { get; private set; }
    public DentalProcedureType ProcedureType { get; private set; }
    public string? Notes { get; private set; }
    public Guid CreatedBy { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public IReadOnlyCollection<DentalProcedureSurface> Surfaces => surfaces;
    internal void Update(DentalProcedureType type, IEnumerable<ToothSurface> selectedSurfaces,
        string? notes, DateTimeOffset updatedAt)
    { Apply(type, selectedSurfaces, notes); UpdatedAt = updatedAt; }
    private void Apply(DentalProcedureType type, IEnumerable<ToothSurface> selectedSurfaces, string? notes)
    {
        if (!Enum.IsDefined(type)) throw new ArgumentOutOfRangeException(nameof(type));
        ProcedureType = type; Notes = DentalText.Optional(notes, nameof(notes), 2000);
        surfaces.Clear();
        foreach (var surface in DentalRules.ValidateSurfaces(selectedSurfaces))
            surfaces.Add(new DentalProcedureSurface(TenantId, Id, surface));
    }
}

public sealed class DentalProcedureSurface : TenantOwnedEntity
{
    private DentalProcedureSurface() { }
    internal DentalProcedureSurface(Guid tenantId, Guid procedureId, ToothSurface surface)
    { TenantId = tenantId; ProcedureId = procedureId; Surface = surface; }
    public Guid ProcedureId { get; private set; }
    public ToothSurface Surface { get; private set; }
}

public sealed class EndodonticRecord : TenantOwnedEntity
{
    private readonly List<EndodonticCanal> canals = [];
    private EndodonticRecord() { }
    internal EndodonticRecord(Guid tenantId, Guid examinationId, Guid patientId, int toothNumber,
        string? notes, IEnumerable<EndodonticCanalInput> canalInputs, Guid createdBy, DateTimeOffset createdAt, RootCanalStage? stage = null, Guid? treatmentId = null, string? restorationType = null, string? postType = null, string? postCanal = null, string? workflowJson = null)
    {
        TenantId = tenantId; ExaminationId = examinationId; PatientId = patientId;
        ToothNumber = PermanentToothCatalog.Get(toothNumber).Number;
        ToothId = PermanentToothCatalog.Get(toothNumber).Id;
        CreatedBy = createdBy; CreatedAt = createdAt; Apply(notes, canalInputs, createdAt, stage, treatmentId, restorationType, postType, postCanal, workflowJson);
    }
    public Guid ExaminationId { get; private set; }
    public Guid PatientId { get; private set; }
    public Guid ToothId { get; private set; }
    public int ToothNumber { get; private set; }
    public RootCanalStage? Stage { get; private set; }
    public string? RestorationType { get; private set; }
    public string? PostType { get; private set; }
    public string? PostCanal { get; private set; }
    public string? WorkflowJson { get; private set; }
    public Guid? TreatmentId { get; private set; }
    public string? Notes { get; private set; }
    public Guid CreatedBy { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public IReadOnlyCollection<EndodonticCanal> Canals => canals;
    internal void Update(string? notes, IEnumerable<EndodonticCanalInput> canalInputs, DateTimeOffset updatedAt, RootCanalStage? stage = null, Guid? treatmentId = null, string? restorationType = null, string? postType = null, string? postCanal = null, string? workflowJson = null) =>
        Apply(notes, canalInputs, updatedAt, stage, treatmentId, restorationType, postType, postCanal, workflowJson);
    private void Apply(string? notes, IEnumerable<EndodonticCanalInput> canalInputs, DateTimeOffset updatedAt, RootCanalStage? stage, Guid? treatmentId, string? restorationType, string? postType, string? postCanal, string? workflowJson)
    {
        if (stage.HasValue && !Enum.IsDefined(stage.Value)) throw new ArgumentOutOfRangeException(nameof(stage));
        if (treatmentId == Guid.Empty || TreatmentId.HasValue && treatmentId != TreatmentId) throw new ArgumentException("The treatment link cannot be changed.", nameof(treatmentId));
        if (restorationType is not (null or "composite" or "post-core" or "post-core-crown" or "crown" or "crown-only")) throw new ArgumentException("Invalid restoration type.");
        if (postType is not (null or "fiber" or "metal" or "custom")) throw new ArgumentException("Invalid post type.");
        if (stage == RootCanalStage.Completed && restorationType is "post-core" or "post-core-crown" && postType is null) throw new ArgumentException("Post type is required.");
        var cleanWorkflow = DentalText.Optional(workflowJson ?? WorkflowJson, nameof(workflowJson), 64000);
        var quickClosed = false;
        if (cleanWorkflow is not null)
        {
            System.Text.Json.JsonDocument parsedWorkflow;
            try { parsedWorkflow = System.Text.Json.JsonDocument.Parse(cleanWorkflow); } catch (System.Text.Json.JsonException error) { throw new ArgumentException("Invalid clinical workflow JSON.", nameof(workflowJson), error); }
            using var document = parsedWorkflow;
            var data = document.RootElement;
            if (data.ValueKind != System.Text.Json.JsonValueKind.Object || !data.TryGetProperty("version", out var version) || version.GetInt32() != 1) throw new ArgumentException("Invalid clinical workflow version.");
            quickClosed = data.TryGetProperty("endoQuickClosed", out var quick) && quick.ValueKind == System.Text.Json.JsonValueKind.True
                && data.TryGetProperty("progress", out var progress) && progress.ValueKind == System.Text.Json.JsonValueKind.Object
                && progress.TryGetProperty(RootTreatmentFlow.QuickClose, out var closure) && closure.ValueKind == System.Text.Json.JsonValueKind.Object
                && closure.TryGetProperty("completed", out var closed) && closed.ValueKind == System.Text.Json.JsonValueKind.True;
            if (stage == RootCanalStage.Completed)
            {
                if (restorationType != "crown-only" && (!data.TryGetProperty("finalMaterial", out var material) || material.GetString() is not ("composite" or "amalgam" or "glass-ionomer"))) throw new ArgumentException("A permanent restoration is required before completion.");
                if ((restorationType == "crown-only" || data.TryGetProperty("needsCrown", out var needed) && needed.GetBoolean()) && (!data.TryGetProperty("crown", out var crown) || !crown.TryGetProperty("completed", out var completed) || completed.GetArrayLength() != 5 || completed.EnumerateArray().Where((item, index) => index != 2).Any(item => item.ValueKind != System.Text.Json.JsonValueKind.True))) throw new ArgumentException("Final crown cementation is not completed.");
            }
        }
        var cleanNotes = DentalText.Optional(notes, nameof(notes), 2000);
        var inputs = canalInputs?.ToArray() ?? throw new ArgumentNullException(nameof(canalInputs));
        if (inputs.Length == 0 && restorationType != "crown-only" && !quickClosed) throw new ArgumentException("At least one canal is required.", nameof(canalInputs));
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var validated = new List<EndodonticCanal>();
        foreach (var input in inputs)
        {
            var name = DentalText.Required(input.Name, nameof(input.Name), 50);
            if (!names.Add(name)) throw new ArgumentException("Canal names must be unique within a record.", nameof(canalInputs));
            validated.Add(new EndodonticCanal(TenantId, Id, name, input.LengthMm, input.Notes, input.FinalFileSize));
        }
        if (postCanal is not null && !validated.Any(c => string.Equals(c.Name, postCanal, StringComparison.OrdinalIgnoreCase))) throw new ArgumentException("The post canal must belong to this tooth.");
        var retained = new List<EndodonticCanal>();
        foreach (var item in validated)
        {
            var existing = canals.FirstOrDefault(c => string.Equals(c.Name, item.Name, StringComparison.OrdinalIgnoreCase));
            if (existing is null) retained.Add(item);
            else { existing.CopyMeasurementsFrom(item); retained.Add(existing); }
        }
        canals.Clear(); canals.AddRange(retained);
        WorkflowJson = cleanWorkflow; Notes = cleanNotes; Stage = stage; TreatmentId = treatmentId; RestorationType = restorationType; PostType = postType; PostCanal = postCanal;
        UpdatedAt = updatedAt;
    }
}

public sealed record EndodonticCanalInput(string Name, decimal? LengthMm, string? Notes, string? FinalFileSize = null);

public sealed class EndodonticCanal : TenantOwnedEntity
{
    private EndodonticCanal() { }
    internal EndodonticCanal(Guid tenantId, Guid endodonticRecordId, string name, decimal? lengthMm, string? notes, string? finalFileSize)
    {
        if (lengthMm is <= 0 or > 50) throw new ArgumentOutOfRangeException(nameof(lengthMm), "Canal length must be between 0 and 50 mm.");
        TenantId = tenantId; EndodonticRecordId = endodonticRecordId;
        Name = DentalText.Required(name, nameof(name), 50); LengthMm = lengthMm;
        FinalFileSize = DentalText.Optional(finalFileSize, nameof(finalFileSize), 50);
        Notes = DentalText.Optional(notes, nameof(notes), 1000);
    }
    public Guid EndodonticRecordId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public decimal? LengthMm { get; private set; }
    public string? FinalFileSize { get; private set; }
    public string? Notes { get; private set; }
    // The replacement was fully validated before any existing measurements are changed.
    internal void CopyMeasurementsFrom(EndodonticCanal validated)
    { LengthMm = validated.LengthMm; FinalFileSize = validated.FinalFileSize; Notes = validated.Notes; }
}

internal static class DentalRules
{
    public static IReadOnlyCollection<ToothSurface> ValidateSurfaces(IEnumerable<ToothSurface>? values)
    {
        var surfaces = values?.Distinct().ToArray() ?? [];
        if (surfaces.Any(x => !Enum.IsDefined(x))) throw new ArgumentOutOfRangeException(nameof(values));
        if (surfaces.Contains(ToothSurface.WholeTooth) && surfaces.Length > 1)
            throw new ArgumentException("Whole tooth cannot be combined with individual surfaces.", nameof(values));
        return surfaces;
    }
}

internal static class DentalText
{
    public static string Required(string value, string parameter, int max)
    {
        if (string.IsNullOrWhiteSpace(value)) throw new ArgumentException("Value is required.", parameter);
        var result = value.Trim();
        return result.Length <= max ? result : throw new ArgumentException($"Value cannot exceed {max} characters.", parameter);
    }
    public static string? Optional(string? value, string parameter, int max) =>
        string.IsNullOrWhiteSpace(value) ? null : Required(value, parameter, max);
}
