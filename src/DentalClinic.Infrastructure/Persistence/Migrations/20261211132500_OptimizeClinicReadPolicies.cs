using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DentalClinic.Infrastructure.Persistence.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261211132500_OptimizeClinicReadPolicies")]
public sealed class OptimizeClinicReadPolicies : Migration
{
    // The scalar subqueries evaluate request-wide checks once per SQL statement.
    // Keep the row's tenant comparison and the existing branch and provisioning rules.
    private const string ScopedTenantAccess = """
        ("TenantId" = (SELECT clinic_security.id('tenant'))
            AND (SELECT clinic_security.member_of(clinic_security.id('tenant'))))
        OR (SELECT clinic_security.platform_admin())
        OR clinic_security.branch_access("TenantId")
        OR ("TenantId" = (SELECT clinic_security.id('provision_tenant'))
            AND (SELECT clinic_security.provision(clinic_security.id('provision_tenant'))))
        """;

    private const string OriginalTenantAccess = """clinic_security.tenant_access("TenantId")""";

    protected override void Up(MigrationBuilder migrationBuilder) =>
        Apply(migrationBuilder, ScopedTenantAccess, "(SELECT pg_has_role(SESSION_USER, 'meddentist_worker', 'member'))");

    protected override void Down(MigrationBuilder migrationBuilder) =>
        Apply(migrationBuilder, OriginalTenantAccess, "pg_has_role(SESSION_USER, 'meddentist_worker', 'member')");

    private static void Apply(MigrationBuilder migrationBuilder, string tenantAccess, string workerAccess)
    {
        migrationBuilder.Sql($"""
            ALTER POLICY row_read ON public.patients USING (
                ({tenantAccess})
                OR clinic_security.backup_access("TenantId")
                OR (clinic_security.public_tenant("TenantId") AND "Id" = clinic_security.id('created_patient'))
                OR clinic_security.booking_patient("Id")
                OR {workerAccess}
            );
            ALTER POLICY row_read ON public.appointments USING (
                ({tenantAccess})
                OR clinic_security.backup_access("TenantId")
                OR clinic_security.booking_access("Id")
                OR (clinic_security.public_tenant("TenantId") AND "Id" = clinic_security.id('created_appointment'))
                OR {workerAccess}
            );
            """);
    }
}
