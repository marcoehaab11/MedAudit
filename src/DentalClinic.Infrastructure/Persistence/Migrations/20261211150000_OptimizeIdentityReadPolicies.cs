using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DentalClinic.Infrastructure.Persistence.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261211150000_OptimizeIdentityReadPolicies")]
public sealed class OptimizeIdentityReadPolicies : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => Apply(migrationBuilder, optimize: true);

    protected override void Down(MigrationBuilder migrationBuilder) => Apply(migrationBuilder, optimize: false);

    private static void Apply(MigrationBuilder migrationBuilder, bool optimize)
    {
        const string worker = "pg_has_role(SESSION_USER, 'meddentist_worker', 'member')";
        const string identity = "clinic_security.identity_access()";
        var identityAccess = optimize ? $"(SELECT {identity})" : identity;
        var workerAccess = optimize ? $"(SELECT {worker})" : worker;
        var memberRows = $"""
            ({TenantRead("\"TenantId\"", optimize)}) OR {identityAccess}
            """;
        var bookingRows = $"""
            {memberRows} OR {ForPurpose("booking", "clinic_security.public_tenant(\"TenantId\")", optimize)} OR {workerAccess}
            """;

        migrationBuilder.Sql($"""
            ALTER POLICY row_read ON public.clinic_users USING ({bookingRows});
            ALTER POLICY row_read ON public.role_permissions USING ({bookingRows});
            ALTER POLICY row_read ON public.user_role_assignments USING ({bookingRows});
            ALTER POLICY row_read ON public.user_permission_profiles USING ({bookingRows});
            ALTER POLICY row_read ON public.tenant_roles USING ({memberRows});
            ALTER POLICY row_read ON public.tenants USING (
                ({TenantRead("\"Id\"", optimize)})
                OR {identityAccess}
                OR {ForPurpose("booking", "clinic_security.public_tenant(\"Id\")", optimize)}
                OR clinic_security.parent_metadata("Id")
                OR (clinic_security.value('purpose') = 'booking' AND "ShowcaseConsent" AND "ShowcasePublished"
                    AND "Status" = 1 AND "SubscriptionExpiresAt" > now())
                OR {workerAccess}
            );
            """);
    }

    private static string TenantRead(string rowTenant, bool optimize)
    {
        var backup = ForPurpose("backup", $"clinic_security.backup_access({rowTenant})", optimize);
        if (!optimize)
            return $"clinic_security.tenant_access({rowTenant}) OR {backup}";

        // A scalar subquery evaluates the current request's checks once per statement.
        // The row still has to match the tenant for membership or provisioning to grant access.
        return $"""
            ({rowTenant} = (SELECT clinic_security.id('tenant'))
                AND (SELECT clinic_security.member_of(clinic_security.id('tenant'))))
            OR (SELECT clinic_security.platform_admin())
            OR {ForPurpose("branches", $"clinic_security.branch_access({rowTenant})", optimize)}
            OR ({rowTenant} = (SELECT clinic_security.id('provision_tenant'))
                AND (SELECT clinic_security.provision(clinic_security.id('provision_tenant'))))
            OR {backup}
            """;
    }

    private static string ForPurpose(string purpose, string predicate, bool optimize) => optimize
        ? $"(CASE WHEN (SELECT clinic_security.value('purpose') = '{purpose}') THEN {predicate} ELSE false END)"
        : predicate;
}
