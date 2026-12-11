using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DentalClinic.Infrastructure.Persistence.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261211170000_ScopeInvitationAcceptanceAudit")]
public sealed class ScopeInvitationAcceptanceAudit : Migration
{
    // The public acceptance endpoint has validated the token and the account password.
    // Only the two audit rows for its specific accepted invitation may be inserted.
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        CREATE POLICY invitation_acceptance_audit ON public.platform_audit_logs FOR INSERT WITH CHECK (
            clinic_security.value('purpose') = 'identity'
            AND "TenantId" = clinic_security.id('provision_tenant')
            AND EXISTS (
                SELECT 1
                FROM public.admin_invitations AS invitation
                WHERE invitation."Id" = clinic_security.id('accepted_invitation')
                  AND invitation."TenantId" = platform_audit_logs."TenantId"
                  AND invitation."UserId" = platform_audit_logs."UserId"
                  AND invitation."Status" = 2
                  AND (
                      ("Action" IN (7, 9) AND "EntityType" = 'AdminInvitation' AND "EntityId" = invitation."Id")
                      OR ("Action" = 10 AND "EntityType" = 'ClinicUser' AND "EntityId" = invitation."UserId")
                  )
            )
        );
        """);

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        DROP POLICY invitation_acceptance_audit ON public.platform_audit_logs;
        """);
}
