using DentalClinic.Application.Common.Exceptions;
using DentalClinic.Application.Common.Interfaces;
using DentalClinic.Domain.Common;
using DentalClinic.Domain.Platform;
using DentalClinic.Domain.Tenancy;
using DentalClinic.Domain.Identity;
using DentalClinic.Domain.Patients;
using DentalClinic.Domain.Doctors;
using DentalClinic.Domain.Appointments;
using DentalClinic.Domain.Dental;
using DentalClinic.Domain.Treatments;
using DentalClinic.Domain.Prescriptions;
using DentalClinic.Domain.Crm;
using DentalClinic.Domain.Finance;
using DentalClinic.Domain.Notifications;
using DentalClinic.Domain.Inventory;
using DentalClinic.Domain.Pharmacy;
using DentalClinic.Domain.ClinicBusiness;
using DentalClinic.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace DentalClinic.Infrastructure.Persistence;

public sealed class ApplicationDbContext(
    DbContextOptions<ApplicationDbContext> options,
    ICurrentTenant currentTenant,
    PlatformWriteScope? platformWriteScope = null,
    DatabaseAccessScope? databaseAccess = null,
    DatabaseSecurityContext? databaseSecurity = null)
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>(options)
{
    public DatabaseAccessScope Access { get; } = databaseAccess ?? new();
    public DbSet<ImplantRecord> ImplantRecords => Set<ImplantRecord>();
    public DbSet<ImplantAttachment> ImplantAttachments => Set<ImplantAttachment>();
    public DbSet<ClinicalPhoto> ClinicalPhotos => Set<ClinicalPhoto>();

    public async Task RefreshDatabaseSecurityAsync(CancellationToken token = default)
    {
        if (databaseSecurity is null) return; // Design-time and manually constructed test contexts.
        if (Database.GetDbConnection().State != System.Data.ConnectionState.Open)
            await Database.OpenConnectionAsync(token);
        await databaseSecurity.ApplyAsync(Database.GetDbConnection(),
            Database.CurrentTransaction?.GetDbTransaction(), token);
    }
    public DbSet<ClinicRegistration> ClinicRegistrations => Set<ClinicRegistration>();
    public DbSet<PlatformMailSettings> PlatformMailSettings => Set<PlatformMailSettings>();
    public DbSet<PlatformEmail> PlatformEmails => Set<PlatformEmail>();
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<TenantConfiguration> TenantConfigurations => Set<TenantConfiguration>();
    public DbSet<ClinicHours> ClinicHours => Set<ClinicHours>();
    public DbSet<ClinicHourPeriod> ClinicHourPeriods => Set<ClinicHourPeriod>();
    public DbSet<ClinicHoliday> ClinicHolidays => Set<ClinicHoliday>();
    public DbSet<UserPreference> UserPreferences => Set<UserPreference>();
    public DbSet<AdminInvitation> AdminInvitations => Set<AdminInvitation>();
    public DbSet<PlatformAuditLog> PlatformAuditLogs => Set<PlatformAuditLog>();
    public DbSet<PlatformHealthProbe> PlatformHealthProbes => Set<PlatformHealthProbe>();
    public DbSet<PlatformHealthEvent> PlatformHealthEvents => Set<PlatformHealthEvent>();
    public DbSet<ClinicUser> ClinicUsers => Set<ClinicUser>();
    public DbSet<TenantRole> TenantRoles => Set<TenantRole>();
    public DbSet<RolePermissionGrant> RolePermissions => Set<RolePermissionGrant>();
    public DbSet<UserRoleAssignment> UserRoleAssignments => Set<UserRoleAssignment>();
    public DbSet<UserPermissionProfile> UserPermissionProfiles => Set<UserPermissionProfile>();
    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<PatientBranchTransfer> PatientBranchTransfers => Set<PatientBranchTransfer>();
    public DbSet<PatientAllergy> PatientAllergies => Set<PatientAllergy>();
    public DbSet<PatientMedicalCondition> PatientMedicalConditions => Set<PatientMedicalCondition>();
    public DbSet<PatientMedication> PatientMedications => Set<PatientMedication>();
    public DbSet<PatientSurgery> PatientSurgeries => Set<PatientSurgery>();
    public DbSet<PatientNumberSequence> PatientNumberSequences => Set<PatientNumberSequence>();
    public DbSet<DoctorProfile> DoctorProfiles => Set<DoctorProfile>();
    public DbSet<DoctorSchedule> DoctorSchedules => Set<DoctorSchedule>();
    public DbSet<DoctorScheduleBreak> DoctorScheduleBreaks => Set<DoctorScheduleBreak>();
    public DbSet<DoctorCompensation> DoctorCompensations => Set<DoctorCompensation>();
    public DbSet<ClinicRoom> ClinicRooms => Set<ClinicRoom>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<BookingInquiry> BookingInquiries => Set<BookingInquiry>();
    public DbSet<BookingPageVisit> BookingPageVisits => Set<BookingPageVisit>();
    public DbSet<Examination> Examinations => Set<Examination>();
    public DbSet<DentalFinding> DentalFindings => Set<DentalFinding>();
    public DbSet<DentalFindingSurface> DentalFindingSurfaces => Set<DentalFindingSurface>();
    public DbSet<DentalProcedure> DentalProcedures => Set<DentalProcedure>();
    public DbSet<DentalProcedureSurface> DentalProcedureSurfaces => Set<DentalProcedureSurface>();
    public DbSet<EndodonticRecord> EndodonticRecords => Set<EndodonticRecord>();
    public DbSet<EndodonticCanal> EndodonticCanals => Set<EndodonticCanal>();
    public DbSet<TreatmentCatalogItem> TreatmentCatalogItems => Set<TreatmentCatalogItem>();
    public DbSet<TreatmentPlan> TreatmentPlans => Set<TreatmentPlan>();
    public DbSet<TreatmentPlanItem> TreatmentPlanItems => Set<TreatmentPlanItem>();
    public DbSet<Treatment> Treatments => Set<Treatment>();
    public DbSet<TreatmentTooth> TreatmentTeeth => Set<TreatmentTooth>();
    public DbSet<MedicationCatalogItem> MedicationCatalogItems => Set<MedicationCatalogItem>();
    public DbSet<Prescription> Prescriptions => Set<Prescription>();
    public DbSet<PrescriptionItem> PrescriptionItems => Set<PrescriptionItem>();
    public DbSet<PrescriptionNumberSequence> PrescriptionNumberSequences => Set<PrescriptionNumberSequence>();
    public DbSet<FollowUp> FollowUps => Set<FollowUp>();
    public DbSet<PublicBookingIdempotencyRecord> PublicBookingIdempotencyRecords => Set<PublicBookingIdempotencyRecord>();
    public DbSet<NotificationDelivery> NotificationDeliveries => Set<NotificationDelivery>();
    public DbSet<NotificationTemplate> NotificationTemplates => Set<NotificationTemplate>();
    public DbSet<NotificationPreference> NotificationPreferences => Set<NotificationPreference>();
    public DbSet<InAppNotification> InAppNotifications => Set<InAppNotification>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<InventoryCategory> InventoryCategories => Set<InventoryCategory>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<CommunicationActivity> CommunicationActivities => Set<CommunicationActivity>();
    public DbSet<FinancialCategory> FinancialCategories => Set<FinancialCategory>();
    public DbSet<MonthlyFinancialReport> MonthlyFinancialReports => Set<MonthlyFinancialReport>();
    public DbSet<Revenue> Revenues => Set<Revenue>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Expense> Expenses => Set<Expense>();
    public DbSet<FixedExpenseSchedule> FixedExpenseSchedules => Set<FixedExpenseSchedule>();
    public DbSet<FixedExpenseDue> FixedExpensesDue => Set<FixedExpenseDue>();
    public DbSet<DoctorCompensationCost> DoctorCompensationCosts => Set<DoctorCompensationCost>();
    public DbSet<FinancialTransaction> FinancialTransactions => Set<FinancialTransaction>();
    public DbSet<LabVendor> LabVendors => Set<LabVendor>();
    public DbSet<LabCase> LabCases => Set<LabCase>();
    public DbSet<LabStatement> LabStatements => Set<LabStatement>();
    public DbSet<LabSettlement> LabSettlements => Set<LabSettlement>();
    public DbSet<InsurancePayer> InsurancePayers => Set<InsurancePayer>();
    public DbSet<PatientInsurance> PatientInsurances => Set<PatientInsurance>();
    public DbSet<InsuranceClaim> InsuranceClaims => Set<InsuranceClaim>();
    public DbSet<InsuranceBatch> InsuranceBatches => Set<InsuranceBatch>();
    public DbSet<InsuranceSettlement> InsuranceSettlements => Set<InsuranceSettlement>();
    public DbSet<ClinicBusinessEvent> ClinicBusinessEvents => Set<ClinicBusinessEvent>();
    public DbSet<ClinicBusinessDocument> ClinicBusinessDocuments => Set<ClinicBusinessDocument>();
    public DbSet<PharmacyDispensing> PharmacyDispensings => Set<PharmacyDispensing>();
    public DbSet<PharmacyDispensingItem> PharmacyDispensingItems => Set<PharmacyDispensingItem>();
    public DbSet<PharmacyDispensingReversal> PharmacyDispensingReversals => Set<PharmacyDispensingReversal>();
    public DbSet<PharmacyDispensingNumberSequence> PharmacyDispensingNumberSequences => Set<PharmacyDispensingNumberSequence>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.Entity<ImplantRecord>(e =>
        {
            e.ToTable("implant_records"); e.HasKey(x => x.Id); e.HasAlternateKey(x => new { x.TenantId, x.Id });
            e.Property(x => x.ExecutedStepsJson).HasColumnType("jsonb").HasDefaultValue("[]");
            e.Property(x => x.WorkflowJson).HasColumnType("jsonb"); e.Property(x => x.AppointmentLinksJson).HasColumnType("jsonb");
            e.Property(x => x.Version).IsConcurrencyToken();
            e.HasIndex(x => new { x.TenantId, x.PatientId, x.ToothNumber });
            e.HasIndex(x => new { x.TenantId, x.TreatmentId }).IsUnique().HasFilter("\"TreatmentId\" IS NOT NULL");
            e.HasOne<Patient>().WithMany().HasForeignKey(x => new { x.TenantId, x.PatientId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<DoctorProfile>().WithMany().HasForeignKey(x => new { x.TenantId, x.DoctorProfileId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Treatment>().WithMany().HasForeignKey(x => new { x.TenantId, x.TreatmentId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            e.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });
        builder.Entity<ImplantAttachment>(e =>
        {
            e.ToTable("implant_attachments"); e.HasKey(x => x.Id);
            e.Property(x => x.FileName).HasMaxLength(200); e.Property(x => x.ContentType).HasMaxLength(100); e.Property(x => x.Section).HasMaxLength(80);
            e.HasOne<ImplantRecord>().WithMany().HasForeignKey(x => new { x.TenantId, x.ImplantRecordId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });
        base.OnModelCreating(builder);
        builder.Entity<ClinicalPhoto>(e =>
        {
            e.ToTable("clinical_photos"); e.HasKey(x => x.Id);
            e.Property(x => x.Category).HasMaxLength(10); e.Property(x => x.FileName).HasMaxLength(200); e.Property(x => x.ContentType).HasMaxLength(50);
            e.HasOne<Treatment>().WithMany().HasForeignKey(x => new { x.TenantId, x.TreatmentId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            e.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });

        builder.Entity<ClinicRegistration>(entity =>
        {
            entity.ToTable("clinic_registrations");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.IdentityUserId).IsUnique();
            entity.HasIndex(x => x.TenantId).IsUnique();
            entity.Property(x => x.Email).HasMaxLength(256);
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.IdentityUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<PlatformMailSettings>(entity => { entity.ToTable("platform_mail_settings"); entity.HasKey(x => x.Id); });
        builder.Entity<PlatformEmail>(entity =>
        {
            entity.ToTable("platform_emails");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.Status, x.NextAttemptAt });
        });

        builder.Entity<Tenant>(entity =>
        {
            entity.ToTable("tenants");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Slug).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Phone).HasMaxLength(50).IsRequired();
            entity.Property(x => x.Email).HasMaxLength(256).IsRequired();
            entity.Property(x => x.Address).HasMaxLength(500).IsRequired();
            entity.Property(x => x.City).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Country).HasMaxLength(100).IsRequired();
            entity.Property(x => x.TimeZone).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Currency).HasMaxLength(3).IsRequired();
            entity.Property(x => x.LogoReference).HasMaxLength(500);
            entity.Property(x => x.Status).HasConversion<int>();
            entity.HasIndex(x => x.Slug).IsUnique();
            entity.HasIndex(x => x.Status);
            entity.HasIndex(x => x.ParentClinicId);
            entity.HasOne<Tenant>().WithMany().HasForeignKey(x => x.ParentClinicId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<AdminInvitation>(entity =>
        {
            entity.ToTable("admin_invitations");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Email).HasMaxLength(256).IsRequired();
            entity.Property(x => x.Role).HasMaxLength(100).IsRequired();
            entity.Property(x => x.TokenHash).HasMaxLength(64).IsRequired();
            entity.Property(x => x.Status).HasConversion<int>();
            entity.HasIndex(x => x.TokenHash).IsUnique();
            entity.HasIndex(x => new { x.TenantId, x.Status });
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
            entity.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ClinicUser>().WithMany().HasForeignKey(x => new { x.TenantId, x.UserId })
                .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ClinicUser>(entity =>
        {
            entity.ToTable("clinic_users");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.DisplayName).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Phone).HasMaxLength(50);
            entity.Property(x => x.Status).HasConversion<int>();
            entity.Property(x => x.IdentityUserId).IsRequired();
            entity.HasIndex(x => new { x.TenantId, x.Status });
            entity.HasIndex(x => new { x.TenantId, x.IdentityUserId }).IsUnique();
            entity.HasAlternateKey(x => new { x.TenantId, x.Id });
            entity.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.IdentityUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });

        builder.Entity<TenantRole>(entity =>
        {
            entity.ToTable("tenant_roles");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(100).IsRequired();
            entity.Property(x => x.NormalizedName).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(500).IsRequired();
            entity.HasIndex(x => new { x.TenantId, x.NormalizedName }).IsUnique();
            entity.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });

        builder.Entity<RolePermissionGrant>(entity =>
        {
            entity.ToTable("role_permissions");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Permission).HasMaxLength(100).IsRequired();
            entity.HasIndex(x => new { x.TenantId, x.RoleId, x.Permission }).IsUnique();
            entity.HasOne<TenantRole>().WithMany().HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Cascade);
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });

        builder.Entity<UserRoleAssignment>(entity =>
        {
            entity.ToTable("user_role_assignments");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.TenantId, x.UserId, x.RoleId }).IsUnique();
            entity.HasOne<ClinicUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<TenantRole>().WithMany().HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });

        builder.Entity<UserPermissionProfile>(entity =>
        {
            entity.ToTable("user_permission_profiles");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Permissions).HasColumnType("text[]").IsRequired();
            entity.HasIndex(x => new { x.TenantId, x.UserId }).IsUnique();
            entity.HasOne<ClinicUser>().WithMany().HasForeignKey(x => new { x.TenantId, x.UserId })
                .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Cascade);
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });

        builder.Entity<Patient>(entity =>
        {
            entity.ToTable("patients");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.PatientNumber).HasMaxLength(20).IsRequired();
            entity.Property(x => x.FirstName).HasMaxLength(100).IsRequired();
            entity.Property(x => x.MiddleName).HasMaxLength(100);
            entity.Property(x => x.LastName).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Gender).HasConversion<int>();
            entity.Property(x => x.Phone).HasMaxLength(50).IsRequired();
            entity.Property(x => x.AlternatePhone).HasMaxLength(50);
            entity.Property(x => x.Email).HasMaxLength(256);
            entity.Property(x => x.Address).HasMaxLength(500);
            entity.Property(x => x.City).HasMaxLength(100);
            entity.Property(x => x.Country).HasMaxLength(100);
            entity.Property(x => x.EmergencyContactName).HasMaxLength(200);
            entity.Property(x => x.EmergencyContactPhone).HasMaxLength(50);
            entity.Property(x => x.Nationality).HasMaxLength(100);
            entity.Property(x => x.Occupation).HasMaxLength(150);
            entity.Property(x => x.MaritalStatus).HasConversion<int?>();
            entity.Property(x => x.Notes).HasMaxLength(2000);
            entity.Property(x => x.MedicalNotes).HasMaxLength(4000);
            entity.Property(x => x.Status).HasConversion<int>();
            entity.HasAlternateKey(x => new { x.TenantId, x.Id });
            entity.HasIndex(x => new { x.TenantId, x.PatientNumber }).IsUnique();
            entity.HasIndex(x => new { x.TenantId, x.Status, x.CreatedAt });
            entity.HasIndex(x => new { x.TenantId, x.Phone });
            entity.HasIndex(x => new { x.TenantId, x.LastName, x.FirstName });
            entity.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });

        builder.Entity<PatientBranchTransfer>(entity =>
        {
            entity.ToTable("patient_branch_transfers");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ClinicalSnapshotJson).HasColumnType("jsonb").IsRequired();
            entity.HasIndex(x => new { x.TenantId, x.TargetPatientId }).IsUnique();
            entity.HasIndex(x => new { x.SourceTenantId, x.SourcePatientId });
            entity.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Patient>().WithMany().HasForeignKey(x => new { x.TenantId, x.TargetPatientId })
                .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });

        builder.Entity<PatientAllergy>(entity => ConfigureMedicalRecord(
            entity, "patient_allergies", nameLength: 200));

        builder.Entity<PatientMedicalCondition>(entity => ConfigureMedicalRecord(
            entity, "patient_medical_conditions", nameLength: 200));

        builder.Entity<PatientMedication>(entity =>
        {
            entity.ToTable("patient_medications");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Dosage).HasMaxLength(200);
            entity.Property(x => x.Notes).HasMaxLength(1000);
            entity.HasIndex(x => new { x.TenantId, x.PatientId });
            entity.HasOne<Patient>().WithMany()
                .HasForeignKey(x => new { x.TenantId, x.PatientId })
                .HasPrincipalKey(x => new { x.TenantId, x.Id })
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });

        builder.Entity<PatientSurgery>(entity =>
        {
            entity.ToTable("patient_surgeries");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Procedure).HasMaxLength(300).IsRequired();
            entity.Property(x => x.Notes).HasMaxLength(1000);
            entity.HasIndex(x => new { x.TenantId, x.PatientId });
            entity.HasOne<Patient>().WithMany()
                .HasForeignKey(x => new { x.TenantId, x.PatientId })
                .HasPrincipalKey(x => new { x.TenantId, x.Id })
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });

        builder.Entity<PatientNumberSequence>(entity =>
        {
            entity.ToTable("patient_number_sequences");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Prefix).HasMaxLength(10).IsRequired();
            entity.HasIndex(x => x.TenantId).IsUnique();
            entity.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });

        builder.Entity<DoctorProfile>(entity =>
        {
            entity.ToTable("doctor_profiles");
            entity.HasKey(x => x.Id);
            entity.HasAlternateKey(x => new { x.TenantId, x.Id });
            entity.Property(x => x.Specialization).HasMaxLength(150).IsRequired();
            entity.Property(x => x.LicenseNumber).HasMaxLength(100).IsRequired(false);
            entity.Property(x => x.Bio).HasMaxLength(2000);
            entity.Property(x => x.Status).HasConversion<int>();
            entity.HasIndex(x => new { x.TenantId, x.ClinicUserId }).IsUnique();
            entity.HasIndex(x => new { x.TenantId, x.LicenseNumber }).IsUnique();
            entity.HasIndex(x => new { x.TenantId, x.Status, x.Specialization });
            entity.HasOne<ClinicUser>().WithOne()
                .HasForeignKey<DoctorProfile>(x => new { x.TenantId, x.ClinicUserId })
                .HasPrincipalKey<ClinicUser>(x => new { x.TenantId, x.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });

        builder.Entity<DoctorSchedule>(entity =>
        {
            entity.ToTable("doctor_schedules");
            entity.HasKey(x => x.Id);
            entity.HasAlternateKey(x => new { x.TenantId, x.Id });
            entity.Property(x => x.DayOfWeek).HasConversion<int>();
            entity.HasIndex(x => new { x.TenantId, x.DoctorProfileId, x.DayOfWeek, x.StartTime });
            entity.HasOne<DoctorProfile>().WithMany()
                .HasForeignKey(x => new { x.TenantId, x.DoctorProfileId })
                .HasPrincipalKey(x => new { x.TenantId, x.Id })
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(x => x.Breaks).WithOne()
                .HasForeignKey(x => new { x.TenantId, x.DoctorScheduleId })
                .HasPrincipalKey(x => new { x.TenantId, x.Id })
                .OnDelete(DeleteBehavior.Cascade);
            entity.Navigation(x => x.Breaks).UsePropertyAccessMode(
                Microsoft.EntityFrameworkCore.PropertyAccessMode.Field);
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });

        builder.Entity<DoctorScheduleBreak>(entity =>
        {
            entity.ToTable("doctor_schedule_breaks");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.TenantId, x.DoctorScheduleId, x.StartTime });
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });

        builder.Entity<DoctorCompensation>(entity =>
        {
            entity.ToTable("doctor_compensations");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.CompensationType).HasConversion<int>();
            entity.Property(x => x.FixedAmount).HasPrecision(18, 2);
            entity.Property(x => x.Percentage).HasPrecision(5, 2);
            entity.HasIndex(x => new { x.TenantId, x.DoctorProfileId, x.EffectiveFrom });
            entity.HasOne<DoctorProfile>().WithMany()
                .HasForeignKey(x => new { x.TenantId, x.DoctorProfileId })
                .HasPrincipalKey(x => new { x.TenantId, x.Id })
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });

        builder.Entity<ClinicRoom>(entity =>
        {
            entity.ToTable("clinic_rooms");
            entity.HasAlternateKey(x => new { x.TenantId, x.Id });
            entity.Property(x => x.Name).HasMaxLength(80);
            entity.HasIndex(x => new { x.TenantId, x.Name }).IsUnique();
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });

        builder.Entity<Appointment>(entity =>
        {
            entity.ToTable("appointments");
            entity.HasKey(x => x.Id);
            entity.HasAlternateKey(x => new { x.TenantId, x.Id });
            entity.Property(x => x.Type).HasConversion<int>();
            entity.Property(x => x.Status).HasConversion<int>();
            entity.Property(x => x.Notes).HasMaxLength(2000);
            entity.Property(x => x.CancellationReason).HasMaxLength(500);
            entity.Property(x => x.BookingReference).HasMaxLength(50);
            entity.Property(x => x.PublicBookingStaffNotes).HasMaxLength(2000);
            entity.Property(x => x.PublicManagementTokenHash).HasMaxLength(64);
            entity.Property(x => x.PublicBookingSource).HasMaxLength(40);
            entity.HasIndex(x => x.PublicManagementTokenHash).IsUnique();
            entity.HasIndex(x => new { x.TenantId, x.StartAt });
            entity.HasIndex(x => new { x.TenantId, x.BookingReference });
            entity.HasIndex(x => new { x.TenantId, x.DoctorProfileId, x.StartAt });
            entity.HasIndex(x => new { x.TenantId, x.PatientId, x.StartAt });
            entity.HasIndex(x => new { x.TenantId, x.Status, x.StartAt });
            entity.HasOne<ClinicRoom>().WithMany()
                .HasForeignKey(x => new { x.TenantId, x.RoomId })
                .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Patient>().WithMany()
                .HasForeignKey(x => new { x.TenantId, x.PatientId })
                .HasPrincipalKey(x => new { x.TenantId, x.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<DoctorProfile>().WithMany()
                .HasForeignKey(x => new { x.TenantId, x.DoctorProfileId })
                .HasPrincipalKey(x => new { x.TenantId, x.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ClinicUser>().WithMany()
                .HasForeignKey(x => new { x.TenantId, x.CreatedBy })
                .HasPrincipalKey(x => new { x.TenantId, x.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });

        builder.Entity<BookingInquiry>(entity =>
        {
            entity.ToTable("booking_inquiries");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.PatientName).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Phone).HasMaxLength(50).IsRequired();
            entity.Property(x => x.Email).HasMaxLength(256);
            entity.Property(x => x.Message).HasMaxLength(2000);
            entity.Property(x => x.StaffNotes).HasMaxLength(2000);
            entity.Property(x => x.Status).HasMaxLength(30).IsRequired();
            entity.Property(x => x.Source).HasMaxLength(40).IsRequired();
            entity.HasIndex(x => new { x.TenantId, x.CreatedAt });
            entity.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });

        builder.Entity<BookingPageVisit>(entity =>
        {
            entity.ToTable("booking_page_visits");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Source).HasMaxLength(40).IsRequired();
            entity.HasIndex(x => new { x.TenantId, x.CreatedAt });
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
            entity.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Examination>(entity =>
        {
            entity.ToTable("examinations"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedNever();
            entity.HasAlternateKey(x => new { x.TenantId, x.Id });
            entity.Property(x => x.Status).HasConversion<int>();
            entity.Property(x => x.Notes).HasMaxLength(4000);
            entity.Property(x => x.Version).IsConcurrencyToken();
            entity.HasIndex(x => new { x.TenantId, x.AppointmentId }).IsUnique();
            entity.HasIndex(x => new { x.TenantId, x.PatientId, x.CreatedAt });
            entity.HasOne<Patient>().WithMany().HasForeignKey(x => new { x.TenantId, x.PatientId })
                .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Appointment>().WithMany().HasForeignKey(x => new { x.TenantId, x.AppointmentId })
                .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ClinicUser>().WithMany().HasForeignKey(x => new { x.TenantId, x.DoctorUserId })
                .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ClinicUser>().WithMany().HasForeignKey(x => new { x.TenantId, x.CreatedBy })
                .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(x => x.Findings).WithOne().HasForeignKey(x => new { x.TenantId, x.ExaminationId })
                .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(x => x.Procedures).WithOne().HasForeignKey(x => new { x.TenantId, x.ExaminationId })
                .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(x => x.EndodonticRecords).WithOne().HasForeignKey(x => new { x.TenantId, x.ExaminationId })
                .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Cascade);
            entity.Navigation(x => x.Findings).UsePropertyAccessMode(PropertyAccessMode.Field);
            entity.Navigation(x => x.Procedures).UsePropertyAccessMode(PropertyAccessMode.Field);
            entity.Navigation(x => x.EndodonticRecords).UsePropertyAccessMode(PropertyAccessMode.Field);
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });

        builder.Entity<DentalFinding>(entity =>
        {
            entity.ToTable("dental_findings"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedNever();
            entity.HasAlternateKey(x => new { x.TenantId, x.Id });
            entity.Property(x => x.FindingType).HasConversion<int>(); entity.Property(x => x.Notes).HasMaxLength(2000);
            entity.HasIndex(x => new { x.TenantId, x.PatientId, x.ToothNumber, x.CreatedAt });
            entity.HasIndex(x => new { x.TenantId, x.ExaminationId });
            entity.HasOne<Patient>().WithMany().HasForeignKey(x => new { x.TenantId, x.PatientId })
                .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ClinicUser>().WithMany().HasForeignKey(x => new { x.TenantId, x.CreatedBy })
                .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(x => x.Surfaces).WithOne().HasForeignKey(x => new { x.TenantId, x.FindingId })
                .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Cascade);
            entity.Navigation(x => x.Surfaces).UsePropertyAccessMode(PropertyAccessMode.Field);
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });
        builder.Entity<DentalFindingSurface>(entity =>
        {
            entity.ToTable("dental_finding_surfaces"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedNever();
            entity.Property(x => x.Surface).HasConversion<int>();
            entity.HasIndex(x => new { x.TenantId, x.FindingId, x.Surface }).IsUnique();
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });

        builder.Entity<DentalProcedure>(entity =>
        {
            entity.ToTable("dental_procedures"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedNever();
            entity.HasAlternateKey(x => new { x.TenantId, x.Id });
            entity.Property(x => x.ProcedureType).HasConversion<int>(); entity.Property(x => x.Notes).HasMaxLength(2000);
            entity.HasIndex(x => new { x.TenantId, x.PatientId, x.ToothNumber, x.CreatedAt });
            entity.HasIndex(x => new { x.TenantId, x.ExaminationId });
            entity.HasOne<Patient>().WithMany().HasForeignKey(x => new { x.TenantId, x.PatientId })
                .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ClinicUser>().WithMany().HasForeignKey(x => new { x.TenantId, x.CreatedBy })
                .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(x => x.Surfaces).WithOne().HasForeignKey(x => new { x.TenantId, x.ProcedureId })
                .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Cascade);
            entity.Navigation(x => x.Surfaces).UsePropertyAccessMode(PropertyAccessMode.Field);
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });
        builder.Entity<DentalProcedureSurface>(entity =>
        {
            entity.ToTable("dental_procedure_surfaces"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedNever();
            entity.Property(x => x.Surface).HasConversion<int>();
            entity.HasIndex(x => new { x.TenantId, x.ProcedureId, x.Surface }).IsUnique();
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });

        builder.Entity<EndodonticRecord>(entity =>
        {
            entity.ToTable("endodontic_records"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedNever();
            entity.HasAlternateKey(x => new { x.TenantId, x.Id }); entity.Property(x => x.Notes).HasMaxLength(2000);
            entity.HasIndex(x => new { x.TenantId, x.PatientId, x.ToothNumber, x.CreatedAt });
            entity.HasIndex(x => new { x.TenantId, x.ExaminationId });
            entity.HasOne<Patient>().WithMany().HasForeignKey(x => new { x.TenantId, x.PatientId })
                .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ClinicUser>().WithMany().HasForeignKey(x => new { x.TenantId, x.CreatedBy })
                .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(x => x.Canals).WithOne().HasForeignKey(x => new { x.TenantId, x.EndodonticRecordId })
                .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Cascade);
            entity.Navigation(x => x.Canals).UsePropertyAccessMode(PropertyAccessMode.Field);
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });
        builder.Entity<EndodonticCanal>(entity =>
        {
            entity.ToTable("endodontic_canals"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedNever();
            entity.Property(x => x.Name).HasMaxLength(50).IsRequired(); entity.Property(x => x.LengthMm).HasPrecision(5, 2);
            entity.Property(x => x.FinalFileSize).HasMaxLength(50);
            entity.Property(x => x.Notes).HasMaxLength(1000);
            entity.HasIndex(x => new { x.TenantId, x.EndodonticRecordId, x.Name }).IsUnique();
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });

        builder.Entity<TreatmentCatalogItem>(entity =>
        {
            entity.ToTable("treatment_catalog_items"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedNever(); entity.HasAlternateKey(x => new { x.TenantId, x.Id });
            entity.Property(x => x.Type).HasConversion<int>(); entity.Property(x => x.Name).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Code).HasMaxLength(50).IsRequired(); entity.Property(x => x.Description).HasMaxLength(1000);
            entity.Property(x => x.DefaultPrice).HasPrecision(18, 2);
            entity.HasIndex(x => new { x.TenantId, x.Code }).IsUnique(); entity.HasIndex(x => new { x.TenantId, x.IsActive, x.Name });
            entity.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });
        builder.Entity<TreatmentPlan>(entity =>
        {
            entity.ToTable("treatment_plans"); entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedNever(); entity.HasAlternateKey(x => new { x.TenantId, x.Id });
            entity.Property(x => x.Title).HasMaxLength(250).IsRequired(); entity.Property(x => x.Notes).HasMaxLength(4000);
            entity.Property(x => x.Status).HasConversion<int>(); entity.Property(x => x.Subtotal).HasPrecision(18, 2);
            entity.Property(x => x.DiscountAmount).HasPrecision(18, 2); entity.Property(x => x.Total).HasPrecision(18, 2);
            entity.Property(x => x.Version).IsConcurrencyToken();
            entity.HasIndex(x => new { x.TenantId, x.PatientId, x.CreatedAt });
            entity.HasIndex(x => new { x.TenantId, x.DoctorProfileId, x.Status, x.CreatedAt });
            entity.HasOne<Patient>().WithMany().HasForeignKey(x => new { x.TenantId, x.PatientId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<DoctorProfile>().WithMany().HasForeignKey(x => new { x.TenantId, x.DoctorProfileId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(x => x.Items).WithOne().HasForeignKey(x => new { x.TenantId, x.TreatmentPlanId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Cascade);
            entity.Navigation(x => x.Items).UsePropertyAccessMode(PropertyAccessMode.Field);
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });
        builder.Entity<TreatmentPlanItem>(entity =>
        {
            entity.ToTable("treatment_plan_items"); entity.HasKey(x => x.Id); entity.Property(x => x.Id).ValueGeneratedNever();
            entity.HasAlternateKey(x => new { x.TenantId, x.Id }); entity.Property(x => x.TreatmentType).HasConversion<int>();
            entity.Property(x => x.TreatmentName).HasMaxLength(200).IsRequired(); entity.Property(x => x.UnitPrice).HasPrecision(18, 2);
            entity.Property(x => x.DiscountAmount).HasPrecision(18, 2); entity.Property(x => x.Total).HasPrecision(18, 2); entity.Property(x => x.Notes).HasMaxLength(2000);
            entity.HasIndex(x => new { x.TenantId, x.TreatmentPlanId }); entity.HasIndex(x => new { x.TenantId, x.TreatmentCatalogItemId });
            entity.HasOne<TreatmentCatalogItem>().WithMany().HasForeignKey(x => new { x.TenantId, x.TreatmentCatalogItemId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });
        builder.Entity<Treatment>(entity =>
        {
            entity.ToTable("treatments"); entity.HasKey(x => x.Id); entity.Property(x => x.Id).ValueGeneratedNever();
            entity.HasAlternateKey(x => new { x.TenantId, x.Id }); entity.Property(x => x.Type).HasConversion<int>();
            entity.Property(x => x.TreatmentName).HasMaxLength(200).IsRequired(); entity.Property(x => x.Status).HasConversion<int>();
            entity.Property(x => x.Price).HasPrecision(18, 2); entity.Property(x => x.Notes).HasMaxLength(4000); entity.Property(x => x.Version).IsConcurrencyToken();
            entity.Property(x => x.ClinicalWorkflowJson).HasColumnType("jsonb");
            entity.Property(x => x.ExecutedStepsJson).HasColumnType("jsonb").HasDefaultValue("[]");
            entity.Property(x => x.FlowComponentKey).HasMaxLength(100);
            entity.HasIndex(x => new { x.TenantId, x.ParentTreatmentId, x.FlowComponentKey }).IsUnique();
            entity.HasOne<Treatment>().WithMany().HasForeignKey(x => new { x.TenantId, x.ParentTreatmentId })
                .HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => new { x.TenantId, x.PatientId, x.CreatedAt }); entity.HasIndex(x => new { x.TenantId, x.DoctorProfileId, x.Status, x.CreatedAt });
            entity.HasIndex(x => new { x.TenantId, x.AppointmentId }); entity.HasIndex(x => new { x.TenantId, x.TreatmentPlanItemId });
            entity.HasOne<Patient>().WithMany().HasForeignKey(x => new { x.TenantId, x.PatientId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<DoctorProfile>().WithMany().HasForeignKey(x => new { x.TenantId, x.DoctorProfileId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<TreatmentCatalogItem>().WithMany().HasForeignKey(x => new { x.TenantId, x.TreatmentCatalogItemId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Appointment>().WithMany().HasForeignKey(x => new { x.TenantId, x.AppointmentId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<TreatmentPlan>().WithMany().HasForeignKey(x => new { x.TenantId, x.TreatmentPlanId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<TreatmentPlanItem>().WithMany().HasForeignKey(x => new { x.TenantId, x.TreatmentPlanItemId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<DentalProcedure>().WithMany().HasForeignKey(x => new { x.TenantId, x.SourceDentalProcedureId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(x => x.Teeth).WithOne().HasForeignKey(x => new { x.TenantId, x.TreatmentId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Cascade);
            entity.Navigation(x => x.Teeth).UsePropertyAccessMode(PropertyAccessMode.Field);
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });
        builder.Entity<TreatmentTooth>(entity =>
        {
            entity.ToTable("treatment_teeth"); entity.HasKey(x => x.Id); entity.Property(x => x.Id).ValueGeneratedNever();
            entity.HasIndex(x => new { x.TenantId, x.TreatmentId, x.ToothNumber }).IsUnique();
            entity.HasIndex(x => new { x.TenantId, x.ToothNumber });
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });

        builder.Entity<MedicationCatalogItem>(entity =>
        {
            entity.ToTable("medication_catalog_items"); entity.HasKey(x => x.Id); entity.Property(x => x.Id).ValueGeneratedNever();
            entity.HasAlternateKey(x => new { x.TenantId, x.Id }); entity.Property(x => x.Name).HasMaxLength(200).IsRequired();
            entity.Property(x => x.GenericName).HasMaxLength(200); entity.Property(x => x.Strength).HasMaxLength(100);
            entity.Property(x => x.Form).HasConversion<int?>(); entity.Property(x => x.Notes).HasMaxLength(1000);
            entity.Property(x => x.Barcode).HasMaxLength(50); entity.Property(x => x.Manufacturer).HasMaxLength(100);
            entity.Property(x => x.ReorderLevel).HasPrecision(18, 4);
            entity.HasIndex(x => new { x.TenantId, x.IsActive, x.Name }); entity.HasIndex(x => new { x.TenantId, x.GenericName });
            entity.HasIndex(x => new { x.TenantId, x.Barcode });
            entity.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });
        builder.Entity<Prescription>(entity =>
        {
            entity.ToTable("prescriptions"); entity.HasKey(x => x.Id); entity.Property(x => x.Id).ValueGeneratedNever();
            entity.HasAlternateKey(x => new { x.TenantId, x.Id }); entity.Property(x => x.PrescriptionNumber).HasMaxLength(30).IsRequired();
            entity.Property(x => x.Status).HasConversion<int>(); entity.Property(x => x.Notes).HasMaxLength(4000);
            entity.Property(x => x.DocumentReference).HasMaxLength(100); entity.Property(x => x.Version).IsConcurrencyToken();
            entity.HasIndex(x => new { x.TenantId, x.PrescriptionNumber }).IsUnique();
            entity.HasIndex(x => new { x.TenantId, x.PatientId, x.CreatedAt }); entity.HasIndex(x => new { x.TenantId, x.DoctorProfileId, x.CreatedAt });
            entity.HasIndex(x => new { x.TenantId, x.Status, x.CreatedAt }); entity.HasIndex(x => x.DocumentReference).IsUnique();
            entity.HasOne<Patient>().WithMany().HasForeignKey(x => new { x.TenantId, x.PatientId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<DoctorProfile>().WithMany().HasForeignKey(x => new { x.TenantId, x.DoctorProfileId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Appointment>().WithMany().HasForeignKey(x => new { x.TenantId, x.AppointmentId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Examination>().WithMany().HasForeignKey(x => new { x.TenantId, x.ExaminationId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Treatment>().WithMany().HasForeignKey(x => new { x.TenantId, x.TreatmentId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ClinicUser>().WithMany().HasForeignKey(x => new { x.TenantId, x.CreatedBy }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ClinicUser>().WithMany().HasForeignKey(x => new { x.TenantId, x.IssuedBy }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(x => x.Items).WithOne().HasForeignKey(x => new { x.TenantId, x.PrescriptionId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Cascade);
            entity.Navigation(x => x.Items).UsePropertyAccessMode(PropertyAccessMode.Field);
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });
        builder.Entity<PrescriptionItem>(entity =>
        {
            entity.ToTable("prescription_items"); entity.HasKey(x => x.Id); entity.Property(x => x.Id).ValueGeneratedNever();
            entity.Property(x => x.MedicationNameSnapshot).HasMaxLength(200).IsRequired(); entity.Property(x => x.GenericNameSnapshot).HasMaxLength(200);
            entity.Property(x => x.StrengthSnapshot).HasMaxLength(100); entity.Property(x => x.FormSnapshot).HasConversion<int?>();
            entity.Property(x => x.Dose).HasMaxLength(100).IsRequired(); entity.Property(x => x.Frequency).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Duration).HasMaxLength(100).IsRequired(); entity.Property(x => x.Route).HasMaxLength(100);
            entity.Property(x => x.Instructions).HasMaxLength(1000).IsRequired(); entity.HasIndex(x => new { x.TenantId, x.PrescriptionId, x.SortOrder });
            entity.HasOne<MedicationCatalogItem>().WithMany().HasForeignKey(x => new { x.TenantId, x.MedicationId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });
        builder.Entity<PrescriptionNumberSequence>(entity =>
        {
            entity.ToTable("prescription_number_sequences"); entity.HasKey(x => x.Id); entity.Property(x => x.Id).ValueGeneratedNever();
            entity.HasIndex(x => x.TenantId).IsUnique(); entity.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });

        builder.Entity<FollowUp>(entity =>
        {
            entity.ToTable("follow_ups"); entity.HasKey(x => x.Id); entity.Property(x => x.Id).ValueGeneratedNever();
            entity.HasAlternateKey(x => new { x.TenantId, x.Id }); entity.Property(x => x.Type).HasConversion<int>();
            entity.Property(x => x.Status).HasConversion<int>(); entity.Property(x => x.Title).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Notes).HasMaxLength(2000); entity.Property(x => x.Version).IsConcurrencyToken();
            entity.HasIndex(x => new { x.TenantId, x.PatientId }); entity.HasIndex(x => new { x.TenantId, x.Status });
            entity.HasIndex(x => new { x.TenantId, x.DueAt }); entity.HasIndex(x => new { x.TenantId, x.AssignedToUserId });
            entity.HasIndex(x => new { x.TenantId, x.Type }); entity.HasIndex(x => new { x.TenantId, x.CreatedAt });
            entity.HasOne<Patient>().WithMany().HasForeignKey(x => new { x.TenantId, x.PatientId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ClinicUser>().WithMany().HasForeignKey(x => new { x.TenantId, x.AssignedToUserId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ClinicUser>().WithMany().HasForeignKey(x => new { x.TenantId, x.CreatedByUserId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Appointment>().WithMany().HasForeignKey(x => new { x.TenantId, x.RelatedAppointmentId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<TreatmentPlan>().WithMany().HasForeignKey(x => new { x.TenantId, x.RelatedTreatmentPlanId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Treatment>().WithMany().HasForeignKey(x => new { x.TenantId, x.RelatedTreatmentId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Prescription>().WithMany().HasForeignKey(x => new { x.TenantId, x.RelatedPrescriptionId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });

        builder.Entity<CommunicationActivity>(entity =>
        {
            entity.ToTable("communication_activities"); entity.HasKey(x => x.Id); entity.Property(x => x.Id).ValueGeneratedNever();
            entity.Property(x => x.Type).HasConversion<int>(); entity.Property(x => x.Direction).HasConversion<int>();
            entity.Property(x => x.Subject).HasMaxLength(200); entity.Property(x => x.Notes).HasMaxLength(1000);
            entity.HasIndex(x => new { x.TenantId, x.PatientId }); entity.HasIndex(x => new { x.TenantId, x.OccurredAt });
            entity.HasOne<Patient>().WithMany().HasForeignKey(x => new { x.TenantId, x.PatientId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ClinicUser>().WithMany().HasForeignKey(x => new { x.TenantId, x.UserId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });

        builder.Entity<MonthlyFinancialReport>(e =>
        {
            e.ToTable("monthly_financial_reports");
            e.HasKey(x => x.Id);
            e.Property(x => x.BranchName).HasMaxLength(200);
            e.Property(x => x.Currency).HasMaxLength(3);
            e.Property(x => x.TotalsJson).HasColumnType("jsonb");
            e.HasIndex(x => new { x.ClinicId, x.Month, x.BranchId }).IsUnique().AreNullsDistinct(false);
        });

        builder.Entity<FinancialCategory>(entity =>
        {
            entity.ToTable("financial_categories"); entity.HasKey(x => x.Id); entity.Property(x => x.Id).ValueGeneratedNever();
            entity.HasAlternateKey(x => new { x.TenantId, x.Id }); entity.Property(x => x.Name).HasMaxLength(150).IsRequired();
            entity.Property(x => x.Code).HasMaxLength(50).IsRequired(); entity.Property(x => x.Type).HasConversion<int>(); entity.Property(x => x.Version).IsConcurrencyToken();
            entity.HasIndex(x => new { x.TenantId, x.Code }).IsUnique(); entity.HasIndex(x => new { x.TenantId, x.Type, x.IsActive });
            entity.HasOne<FinancialCategory>().WithMany().HasForeignKey(x => new { x.TenantId, x.ParentId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });
        builder.Entity<Revenue>(entity =>
        {
            entity.ToTable("revenues"); entity.HasKey(x => x.Id); entity.Property(x => x.Id).ValueGeneratedNever(); entity.HasAlternateKey(x => new { x.TenantId, x.Id });
            entity.Property(x => x.Amount).HasPrecision(18, 2); entity.Property(x => x.Currency).HasMaxLength(3).IsRequired(); entity.Property(x => x.Description).HasMaxLength(500).IsRequired();
            entity.HasIndex(x => new { x.TenantId, x.OccurredAt }); entity.HasIndex(x => new { x.TenantId, x.PatientId }); entity.HasIndex(x => new { x.TenantId, x.DoctorProfileId }); entity.HasIndex(x => new { x.TenantId, x.CategoryId });
            entity.HasIndex(x => new { x.TenantId, x.TreatmentId }).IsUnique().HasFilter("\"TreatmentId\" IS NOT NULL");
            entity.HasOne<FinancialCategory>().WithMany().HasForeignKey(x => new { x.TenantId, x.CategoryId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Patient>().WithMany().HasForeignKey(x => new { x.TenantId, x.PatientId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Treatment>().WithMany().HasForeignKey(x => new { x.TenantId, x.TreatmentId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<TreatmentPlan>().WithMany().HasForeignKey(x => new { x.TenantId, x.TreatmentPlanId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<DoctorProfile>().WithMany().HasForeignKey(x => new { x.TenantId, x.DoctorProfileId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });
        builder.Entity<Payment>(entity =>
        {
            entity.ToTable("payments"); entity.HasKey(x => x.Id); entity.Property(x => x.Id).ValueGeneratedNever(); entity.HasAlternateKey(x => new { x.TenantId, x.Id });
            entity.Property(x => x.Amount).HasPrecision(18, 2); entity.Property(x => x.Currency).HasMaxLength(3).IsRequired(); entity.Property(x => x.PaymentMethod).HasConversion<int>(); entity.Property(x => x.Reference).HasMaxLength(150); entity.Property(x => x.Notes).HasMaxLength(1000);
            entity.HasIndex(x => new { x.TenantId, x.PaidAt }); entity.HasIndex(x => new { x.TenantId, x.PatientId }); entity.HasIndex(x => new { x.TenantId, x.RevenueId }); entity.HasIndex(x => new { x.TenantId, x.TreatmentId });
            entity.HasOne<Revenue>().WithMany().HasForeignKey(x => new { x.TenantId, x.RevenueId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Patient>().WithMany().HasForeignKey(x => new { x.TenantId, x.PatientId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Treatment>().WithMany().HasForeignKey(x => new { x.TenantId, x.TreatmentId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ClinicUser>().WithMany().HasForeignKey(x => new { x.TenantId, x.CreatedBy }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });
        builder.Entity<Expense>(entity =>
        {
            entity.ToTable("expenses"); entity.HasKey(x => x.Id); entity.Property(x => x.Id).ValueGeneratedNever(); entity.HasAlternateKey(x => new { x.TenantId, x.Id });
            entity.Property(x => x.Amount).HasPrecision(18, 2); entity.Property(x => x.Currency).HasMaxLength(3).IsRequired(); entity.Property(x => x.Description).HasMaxLength(500).IsRequired(); entity.Property(x => x.VendorName).HasMaxLength(200); entity.Property(x => x.Reference).HasMaxLength(150); entity.Property(x => x.Notes).HasMaxLength(1000);
            entity.HasIndex(x => new { x.TenantId, x.ExpenseDate }); entity.HasIndex(x => new { x.TenantId, x.CategoryId });
            entity.HasOne<FinancialCategory>().WithMany().HasForeignKey(x => new { x.TenantId, x.CategoryId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ClinicUser>().WithMany().HasForeignKey(x => new { x.TenantId, x.CreatedBy }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });
        builder.Entity<FixedExpenseSchedule>(entity =>
        {
            entity.ToTable("fixed_expense_schedules");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedNever();
            entity.HasAlternateKey(x => new { x.TenantId, x.Id });
            entity.Property(x => x.Name).HasMaxLength(500);
            entity.Property(x => x.Beneficiary).HasMaxLength(200);
            entity.Property(x => x.MonthlyAmount).HasPrecision(18, 2);
            entity.HasIndex(x => new { x.TenantId, x.Name }).IsUnique();
            entity.HasOne<FinancialCategory>().WithMany().HasForeignKey(x => new { x.TenantId, x.CategoryId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });
        builder.Entity<FixedExpenseDue>(entity =>
        {
            entity.ToTable("fixed_expenses_due");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedNever();
            entity.Property(x => x.Currency).HasMaxLength(3);
            entity.HasIndex(x => new { x.TenantId, x.ScheduleId, x.Month }).IsUnique();
            entity.HasIndex(x => new { x.TenantId, x.ExpenseId }).IsUnique();
            entity.HasOne<FixedExpenseSchedule>().WithMany().HasForeignKey(x => new { x.TenantId, x.ScheduleId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Expense>().WithMany().HasForeignKey(x => new { x.TenantId, x.ExpenseId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });
        builder.Entity<DoctorCompensationCost>(entity =>
        {
            entity.ToTable("doctor_compensation_costs", table => table.HasCheckConstraint("CK_doctor_compensation_cost_source",
                """("TreatmentId" IS NOT NULL AND "WorkDate" IS NULL AND "ApprovedByUserId" IS NULL) OR ("TreatmentId" IS NULL AND "PaymentId" IS NULL AND "WorkDate" IS NOT NULL AND "ApprovedByUserId" IS NOT NULL)"""));
            entity.HasKey(x => x.Id); entity.Property(x => x.Id).ValueGeneratedNever(); entity.HasAlternateKey(x => new { x.TenantId, x.Id });
            entity.Property(x => x.Amount).HasPrecision(18, 2); entity.Property(x => x.Currency).HasMaxLength(3).IsRequired(); entity.Property(x => x.CompensationRuleSnapshot).HasMaxLength(500).IsRequired();
            entity.HasIndex(x => new { x.TenantId, x.TreatmentId }).IsUnique().HasFilter("\"PaymentId\" IS NULL");
            entity.HasIndex(x => new { x.TenantId, x.DoctorProfileId, x.WorkDate })
                .HasDatabaseName("IX_doctor_costs_approved_work_day").IsUnique().HasFilter("\"WorkDate\" IS NOT NULL");
            entity.HasIndex(x => new { x.TenantId, x.PaymentId }).IsUnique();
            entity.HasOne<Payment>().WithMany().HasForeignKey(x => new { x.TenantId, x.PaymentId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict); entity.HasIndex(x => new { x.TenantId, x.DoctorProfileId }); entity.HasIndex(x => new { x.TenantId, x.OccurredAt });
            entity.HasOne<Treatment>().WithMany().HasForeignKey(x => new { x.TenantId, x.TreatmentId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<DoctorProfile>().WithMany().HasForeignKey(x => new { x.TenantId, x.DoctorProfileId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });
        builder.Entity<FinancialTransaction>(entity =>
        {
            entity.ToTable("financial_transactions"); entity.HasKey(x => x.Id); entity.Property(x => x.Id).ValueGeneratedNever();
            entity.Property(x => x.Type).HasConversion<int>(); entity.Property(x => x.Amount).HasPrecision(18, 2); entity.Property(x => x.Currency).HasMaxLength(3).IsRequired(); entity.Property(x => x.SourceType).HasConversion<int>(); entity.Property(x => x.Description).HasMaxLength(500).IsRequired();
            entity.HasIndex(x => new { x.TenantId, x.OccurredAt }); entity.HasIndex(x => new { x.TenantId, x.SourceType, x.SourceId }).IsUnique();
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });

        builder.Entity<PlatformAuditLog>(entity =>
        {
            entity.ToTable("platform_audit_logs");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Action).HasConversion<int>();
            entity.Property(x => x.EntityType).HasMaxLength(100).IsRequired();
            entity.Property(x => x.CorrelationId).HasMaxLength(100);
            entity.HasIndex(x => new { x.TenantId, x.OccurredAt });
            entity.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<PlatformHealthProbe>(entity =>
        {
            entity.ToTable("platform_health_probes");
            entity.HasKey(x => x.Key);
            entity.Property(x => x.Key).HasMaxLength(80);
            entity.Property(x => x.Name).HasMaxLength(120).IsRequired();
            entity.Property(x => x.State).HasConversion<int>();
            entity.Property(x => x.LastError).HasMaxLength(500);
        });

        builder.Entity<PlatformHealthEvent>(entity =>
        {
            entity.ToTable("platform_health_events");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ProbeKey).HasMaxLength(80).IsRequired();
            entity.Property(x => x.State).HasConversion<int>();
            entity.Property(x => x.Details).HasMaxLength(500);
            entity.HasIndex(x => x.OccurredAt);
        });

        builder.Entity<TenantConfiguration>(entity =>
        {
            entity.ToTable("tenant_configurations");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Culture).HasMaxLength(10).IsRequired();
            entity.Property(x => x.TimeZone).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Currency).HasMaxLength(3).IsRequired();
            entity.Property(x => x.PublicBookingEnabled).HasDefaultValue(false);
            entity.Property(x => x.PublicBookingHorizonDays).HasDefaultValue(30);
            entity.Property(x => x.PublicPriceVisibility).HasDefaultValue(true);

            entity.Property(x => x.ArabicName).HasMaxLength(200);
            entity.Property(x => x.Description).HasMaxLength(1000);
            entity.Property(x => x.ArabicDescription).HasMaxLength(1000);
            entity.Property(x => x.SecondaryPhone).HasMaxLength(50);
            entity.Property(x => x.Website).HasMaxLength(256);
            entity.Property(x => x.ArabicAddress).HasMaxLength(500);
            entity.Property(x => x.TaxNumber).HasMaxLength(50);
            entity.Property(x => x.FaviconReference).HasMaxLength(500);

            entity.Property(x => x.PrimaryColor).HasMaxLength(7).HasDefaultValue("#1e40af");
            entity.Property(x => x.SecondaryColor).HasMaxLength(7).HasDefaultValue("#0284c7");
            entity.Property(x => x.AccentColor).HasMaxLength(7).HasDefaultValue("#f59e0b");
            entity.Property(x => x.DefaultLanguage).HasMaxLength(5).HasDefaultValue("en");
            entity.Property(x => x.SupportedLanguages).HasMaxLength(50).HasDefaultValue("en,ar");

            entity.Property(x => x.CurrencySymbol).HasMaxLength(10).HasDefaultValue("$");
            entity.Property(x => x.SymbolPosition).HasMaxLength(10).HasDefaultValue("Before");

            entity.Property(x => x.PrescriptionPrefix).HasMaxLength(10).HasDefaultValue("RX-");
            entity.Property(x => x.DefaultPrescriptionLanguage).HasMaxLength(5).HasDefaultValue("en");
            entity.Property(x => x.DefaultInstructionsLanguage).HasMaxLength(5).HasDefaultValue("en");

            entity.Property(x => x.DefaultPaymentMethod).HasMaxLength(50).HasDefaultValue("Cash");
            entity.Property(x => x.ReceiptPrefix).HasMaxLength(10).HasDefaultValue("REC-");
            entity.Property(x => x.ExpensePrefix).HasMaxLength(10).HasDefaultValue("EXP-");

            entity.Property(x => x.Version).IsConcurrencyToken();

            entity.HasIndex(x => x.TenantId).IsUnique();
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });

        builder.Entity<ClinicHours>(entity =>
        {
            entity.ToTable("clinic_hours");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.DayOfWeek).IsRequired();
            entity.HasMany(x => x.Periods).WithOne().HasForeignKey(x => x.ClinicHoursId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(x => new { x.TenantId, x.DayOfWeek }).IsUnique();
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });

        builder.Entity<ClinicHourPeriod>(entity =>
        {
            entity.ToTable("clinic_hour_periods");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.StartTime).IsRequired();
            entity.Property(x => x.EndTime).IsRequired();
            entity.Property(x => x.PeriodType).HasConversion<int>().IsRequired();
        });

        builder.Entity<ClinicHoliday>(entity =>
        {
            entity.ToTable("clinic_holidays");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(200).IsRequired();
            entity.Property(x => x.ArabicName).HasMaxLength(200);
            entity.Property(x => x.Reason).HasMaxLength(500);
            entity.HasIndex(x => new { x.TenantId, x.StartDate, x.EndDate });
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });

        builder.Entity<UserPreference>(entity =>
        {
            entity.ToTable("user_preferences");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Language).HasMaxLength(5).HasDefaultValue("en");
            entity.Property(x => x.Theme).HasMaxLength(10).HasDefaultValue("Light");
            entity.Property(x => x.DateFormat).HasMaxLength(20).HasDefaultValue("YYYY-MM-DD");
            entity.Property(x => x.TimeFormat).HasMaxLength(20).HasDefaultValue("24h");
            entity.Property(x => x.DefaultCalendarView).HasMaxLength(20).HasDefaultValue("timeGridWeek");
            entity.HasIndex(x => new { x.TenantId, x.UserId }).IsUnique();
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });

        builder.Entity<PublicBookingIdempotencyRecord>(entity =>
        {
            entity.ToTable("public_booking_idempotency_records");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.IdempotencyKey).HasMaxLength(100).IsRequired();
            entity.Property(x => x.RequestHash).HasMaxLength(64).IsRequired();
            entity.Property(x => x.BookingReference).HasMaxLength(50).IsRequired();
            entity.HasIndex(x => new { x.TenantId, x.IdempotencyKey }).IsUnique();
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });

        builder.Entity<NotificationDelivery>(entity =>
        {
            entity.ToTable("notification_deliveries");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Destination).HasMaxLength(200).IsRequired();
            entity.Property(x => x.TemplateName).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Subject).HasMaxLength(250);
            entity.Property(x => x.Language).HasMaxLength(10).IsRequired();
            entity.HasIndex(x => new { x.TenantId, x.CreatedAt });
            entity.HasIndex(x => new { x.TenantId, x.IdempotencyKey }).IsUnique().HasFilter("\"IdempotencyKey\" IS NOT NULL");
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });

        builder.Entity<NotificationTemplate>(entity =>
        {
            entity.ToTable("notification_templates");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Language).HasMaxLength(10).IsRequired();
            entity.Property(x => x.Subject).HasMaxLength(250);
            entity.HasIndex(x => new { x.TenantId, x.Name, x.Channel, x.Language }).IsUnique();
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });

        builder.Entity<NotificationPreference>(entity =>
        {
            entity.ToTable("notification_preferences");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.EventType).HasMaxLength(100).IsRequired();
            entity.HasIndex(x => new { x.TenantId, x.EventType, x.Channel }).IsUnique();
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });

        builder.Entity<InAppNotification>(entity =>
        {
            entity.ToTable("in_app_notifications");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Title).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Type).HasMaxLength(50).IsRequired();
            entity.HasIndex(x => new { x.TenantId, x.UserId, x.IsRead, x.CreatedAt });
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });

        builder.Entity<OutboxMessage>(entity =>
        {
            entity.ToTable("outbox_messages");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.EventType).HasMaxLength(100).IsRequired();
            entity.HasIndex(x => new { x.Status, x.NextAttemptAt, x.OccurredAt });
        });

        builder.Entity<InventoryCategory>(entity =>
        {
            entity.ToTable("inventory_categories");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(100).IsRequired();
            entity.Property(x => x.ArabicName).HasMaxLength(100);
            entity.HasIndex(x => new { x.TenantId, x.Name });
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });

        builder.Entity<Supplier>(entity =>
        {
            entity.ToTable("suppliers");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(100).IsRequired();
            entity.Property(x => x.ContactPerson).HasMaxLength(100);
            entity.Property(x => x.Phone).HasMaxLength(50);
            entity.Property(x => x.Email).HasMaxLength(100);
            entity.HasIndex(x => new { x.TenantId, x.Name });
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });

        builder.Entity<InventoryItem>(entity =>
        {
            entity.ToTable("inventory_items");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(150).IsRequired();
            entity.Property(x => x.ArabicName).HasMaxLength(150);
            entity.Property(x => x.Sku).HasMaxLength(50).IsRequired();
            entity.Property(x => x.UnitOfMeasure).HasMaxLength(50).IsRequired();
            entity.Property(x => x.MinimumStockLevel).HasPrecision(18, 4);
            entity.Property(x => x.ReorderLevel).HasPrecision(18, 4);
            entity.Property(x => x.CurrentCost).HasPrecision(18, 2);
            entity.HasIndex(x => new { x.TenantId, x.Sku }).IsUnique();
            entity.HasIndex(x => new { x.TenantId, x.CategoryId });
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });

        builder.Entity<StockMovement>(entity =>
        {
            entity.ToTable("stock_movements");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Quantity).HasPrecision(18, 4);
            entity.Property(x => x.UnitCost).HasPrecision(18, 2);
            entity.Property(x => x.TotalCost).HasPrecision(18, 2);
            entity.Property(x => x.Reference).HasMaxLength(100).IsRequired();
            entity.HasIndex(x => new { x.TenantId, x.ItemId, x.OccurredAt });
            entity.HasIndex(x => new { x.TenantId, x.OccurredAt });
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });

        builder.Entity<PharmacyDispensing>(entity =>
        {
            entity.ToTable("pharmacy_dispensings");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedNever();
            entity.HasAlternateKey(x => new { x.TenantId, x.Id });
            entity.Property(x => x.DispensingNumber).HasMaxLength(50).IsRequired();
            entity.Property(x => x.Status).HasConversion<int>();
            entity.Property(x => x.Notes).HasMaxLength(2000);
            entity.Property(x => x.Version).IsConcurrencyToken();
            entity.HasIndex(x => new { x.TenantId, x.DispensingNumber }).IsUnique();
            entity.HasIndex(x => new { x.TenantId, x.PrescriptionId });
            entity.HasIndex(x => new { x.TenantId, x.PatientId, x.DispensedAt });
            entity.HasIndex(x => new { x.TenantId, x.DispensedByUserId, x.DispensedAt });
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });

        builder.Entity<PharmacyDispensingItem>(entity =>
        {
            entity.ToTable("pharmacy_dispensing_items");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.QuantityDispensed).HasPrecision(18, 4);
            entity.Property(x => x.UnitCost).HasPrecision(18, 2);
            entity.Property(x => x.TotalCost).HasPrecision(18, 2);
            entity.HasIndex(x => new { x.TenantId, x.DispensingId });
            entity.HasIndex(x => new { x.TenantId, x.PrescriptionItemId });
            entity.HasIndex(x => new { x.TenantId, x.InventoryItemId });
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });

        builder.Entity<PharmacyDispensingReversal>(entity =>
        {
            entity.ToTable("pharmacy_dispensing_reversals");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Reason).HasMaxLength(1000).IsRequired();
            entity.HasIndex(x => new { x.TenantId, x.DispensingId }).IsUnique();
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });

        builder.Entity<PharmacyDispensingNumberSequence>(entity =>
        {
            entity.ToTable("pharmacy_dispensing_number_sequences");
            entity.HasKey(x => new { x.TenantId, x.LastValue });
            entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
        });

        builder.Entity<LabVendor>(e => { e.ToTable("lab_vendors"); e.HasKey(x => x.Id); e.Property(x => x.Name).HasMaxLength(200); e.Property(x => x.Phone).HasMaxLength(50); e.Property(x => x.Notes).HasMaxLength(1000); e.HasIndex(x => new { x.TenantId, x.Name }); e.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId); });
        builder.Entity<LabCase>(e => { e.ToTable("lab_cases"); e.HasKey(x => x.Id); e.Property(x => x.WorkType).HasMaxLength(150); e.Property(x => x.Teeth).HasMaxLength(100); e.Property(x => x.Material).HasMaxLength(100); e.Property(x => x.Shade).HasMaxLength(50); e.Property(x => x.Instructions).HasMaxLength(3000); e.Property(x => x.LastUpdateNote).HasMaxLength(1000); e.Property(x => x.Cost).HasPrecision(18, 2); e.Property(x => x.Status).HasConversion<int>(); e.HasIndex(x => new { x.TenantId, x.VendorId, x.DueAt }); e.HasIndex(x => new { x.TenantId, x.PatientId }); e.HasIndex(x => new { x.TenantId, x.StatementId }); e.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId); });
        builder.Entity<LabStatement>(e => { e.ToTable("lab_statements"); e.HasKey(x => x.Id); e.Property(x => x.Reference).HasMaxLength(100); e.HasIndex(x => new { x.TenantId, x.VendorId, x.CreatedAt }); e.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId); });
        builder.Entity<LabSettlement>(e => { e.ToTable("lab_settlements"); e.HasKey(x => x.Id); e.Property(x => x.Amount).HasPrecision(18, 2); e.Property(x => x.Reference).HasMaxLength(100); e.HasIndex(x => new { x.TenantId, x.StatementId }); e.HasIndex(x => new { x.TenantId, x.CaseId }); e.HasIndex(x => new { x.TenantId, x.ExpenseId }).IsUnique(); e.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId); });
        builder.Entity<InsurancePayer>(e => { e.ToTable("insurance_payers"); e.HasKey(x => x.Id); e.Property(x => x.Name).HasMaxLength(200); e.Property(x => x.ContractNumber).HasMaxLength(100); e.Property(x => x.Kind).HasConversion<int>(); e.HasIndex(x => new { x.TenantId, x.Name }); e.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId); });
        builder.Entity<PatientInsurance>(e => { e.ToTable("patient_insurances"); e.HasKey(x => x.Id); e.Property(x => x.MemberNumber).HasMaxLength(100); e.Property(x => x.ReferralNumber).HasMaxLength(100); e.HasIndex(x => new { x.TenantId, x.PatientId }); e.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId); });
        builder.Entity<InsuranceClaim>(e => { e.ToTable("insurance_claims"); e.HasKey(x => x.Id); e.Property(x => x.RequestedAmount).HasPrecision(18, 2); e.Property(x => x.PatientShare).HasPrecision(18, 2); e.Property(x => x.ApprovedAmount).HasPrecision(18, 2); e.Property(x => x.Status).HasConversion<int>(); e.Property(x => x.ApprovalNumber).HasMaxLength(100); e.Property(x => x.ExternalClaimNumber).HasMaxLength(100); e.Property(x => x.Notes).HasMaxLength(2000); e.HasIndex(x => new { x.TenantId, x.PatientId }); e.HasIndex(x => new { x.TenantId, x.BatchId }); e.HasIndex(x => new { x.TenantId, x.TreatmentId, x.PatientInsuranceId }).IsUnique(); e.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId); });
        builder.Entity<InsuranceBatch>(e => { e.ToTable("insurance_batches"); e.HasKey(x => x.Id); e.Property(x => x.Reference).HasMaxLength(100); e.HasIndex(x => new { x.TenantId, x.PayerId, x.CreatedAt }); e.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId); });
        builder.Entity<InsuranceSettlement>(e => { e.ToTable("insurance_settlements"); e.HasKey(x => x.Id); e.Property(x => x.Amount).HasPrecision(18, 2); e.Property(x => x.Reference).HasMaxLength(100); e.HasIndex(x => new { x.TenantId, x.ClaimId }); e.HasIndex(x => new { x.TenantId, x.BatchId }); e.HasIndex(x => new { x.TenantId, x.PaymentId }).IsUnique(); e.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId); });
        builder.Entity<ClinicBusinessEvent>(e => { e.ToTable("clinic_business_events"); e.HasKey(x => x.Id); e.Property(x => x.EntityType).HasMaxLength(40); e.Property(x => x.Action).HasMaxLength(60); e.Property(x => x.Details).HasMaxLength(1000); e.HasIndex(x => new { x.TenantId, x.EntityType, x.EntityId, x.OccurredAt }); e.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId); });
        builder.Entity<ClinicBusinessDocument>(e => { e.ToTable("clinic_business_documents"); e.HasKey(x => x.Id); e.Property(x => x.EntityType).HasMaxLength(40); e.Property(x => x.FileName).HasMaxLength(200); e.Property(x => x.ContentType).HasMaxLength(100); e.HasIndex(x => new { x.TenantId, x.EntityType, x.EntityId }); e.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId); });

        builder.Entity<LabCase>(e =>
        {
            e.HasOne<LabVendor>().WithMany().HasForeignKey(x => new { x.TenantId, x.VendorId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Patient>().WithMany().HasForeignKey(x => new { x.TenantId, x.PatientId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Treatment>().WithMany().HasForeignKey(x => new { x.TenantId, x.TreatmentId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<LabStatement>().WithMany().HasForeignKey(x => new { x.TenantId, x.StatementId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<LabStatement>(e => e.HasOne<LabVendor>().WithMany().HasForeignKey(x => new { x.TenantId, x.VendorId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict));
        builder.Entity<LabSettlement>(e =>
        {
            e.HasOne<LabStatement>().WithMany().HasForeignKey(x => new { x.TenantId, x.StatementId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<LabCase>().WithMany().HasForeignKey(x => new { x.TenantId, x.CaseId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Expense>().WithMany().HasForeignKey(x => new { x.TenantId, x.ExpenseId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<PatientInsurance>(e =>
        {
            e.HasOne<Patient>().WithMany().HasForeignKey(x => new { x.TenantId, x.PatientId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<InsurancePayer>().WithMany().HasForeignKey(x => new { x.TenantId, x.PayerId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<InsuranceClaim>(e =>
        {
            e.HasOne<PatientInsurance>().WithMany().HasForeignKey(x => new { x.TenantId, x.PatientInsuranceId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Patient>().WithMany().HasForeignKey(x => new { x.TenantId, x.PatientId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Treatment>().WithMany().HasForeignKey(x => new { x.TenantId, x.TreatmentId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<InsuranceBatch>().WithMany().HasForeignKey(x => new { x.TenantId, x.BatchId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<InsuranceBatch>(e => e.HasOne<InsurancePayer>().WithMany().HasForeignKey(x => new { x.TenantId, x.PayerId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict));
        builder.Entity<InsuranceSettlement>(e =>
        {
            e.HasOne<InsuranceClaim>().WithMany().HasForeignKey(x => new { x.TenantId, x.ClaimId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<InsuranceBatch>().WithMany().HasForeignKey(x => new { x.TenantId, x.BatchId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Payment>().WithMany().HasForeignKey(x => new { x.TenantId, x.PaymentId }).HasPrincipalKey(x => new { x.TenantId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ApplicationUser>(entity =>
        {
            entity.HasIndex(x => x.TenantId);
            entity.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
        });
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        EnforceTenantBoundary();
        return base.SaveChangesAsync(cancellationToken);
    }

    public override int SaveChanges()
    {
        EnforceTenantBoundary();
        return base.SaveChanges();
    }

    private void EnforceTenantBoundary()
    {
        foreach (var entry in ChangeTracker.Entries<ITenantOwned>()
                     .Where(x => x.State is EntityState.Added or EntityState.Modified or EntityState.Deleted))
        {
            var tenantId = platformWriteScope?.TenantId
                ?? (currentTenant.IsAvailable
                    ? currentTenant.RequireTenantId()
                    : entry.Entity.TenantId != Guid.Empty ? entry.Entity.TenantId : throw new TenantUnavailableException());
            var property = entry.Property(nameof(ITenantOwned.TenantId));

            if (entry.State == EntityState.Added && (Guid)property.CurrentValue! == Guid.Empty)
            {
                property.CurrentValue = tenantId;
            }

            var currentValue = (Guid)property.CurrentValue!;
            var tenantWasChanged = entry.State == EntityState.Modified && property.IsModified &&
                (Guid)property.OriginalValue! != currentValue;
            if (currentValue != tenantId || tenantWasChanged)
            {
                throw new ForbiddenAccessException("Cross-tenant persistence is forbidden.");
            }
        }
    }

    private void ConfigureMedicalRecord<TEntity>(
        Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<TEntity> entity,
        string table,
        int nameLength)
        where TEntity : TenantOwnedEntity
    {
        entity.ToTable(table);
        entity.HasKey(x => x.Id);
        entity.Property("Name").HasMaxLength(nameLength).IsRequired();
        entity.Property("Notes").HasMaxLength(1000);
        entity.HasIndex(nameof(ITenantOwned.TenantId), "PatientId");
        entity.HasOne<Patient>().WithMany()
            .HasForeignKey(nameof(ITenantOwned.TenantId), "PatientId")
            .HasPrincipalKey(nameof(ITenantOwned.TenantId), nameof(TenantOwnedEntity.Id))
            .OnDelete(DeleteBehavior.Cascade);
        entity.HasQueryFilter(x => currentTenant.IsAvailable && x.TenantId == currentTenant.TenantId);
    }
}
