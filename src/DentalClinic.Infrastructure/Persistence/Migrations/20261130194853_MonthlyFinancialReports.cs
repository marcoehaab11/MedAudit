using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DentalClinic.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class MonthlyFinancialReports : Migration
    {
        private static readonly string[] UniqueReportScopeColumns = ["ClinicId", "Month", "BranchId"];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "monthly_financial_reports",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    ClinicId = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: true),
                    BranchName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    IncludedBranches = table.Column<Guid[]>(type: "uuid[]", nullable: false),
                    Month = table.Column<DateOnly>(type: "date", nullable: false),
                    IssuedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    TotalsJson = table.Column<string>(type: "jsonb", nullable: false),
                    Html = table.Column<string>(type: "text", nullable: false),
                    Pdf = table.Column<byte[]>(type: "bytea", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_monthly_financial_reports", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_monthly_financial_reports_ClinicId_Month_BranchId",
                table: "monthly_financial_reports",
                columns: UniqueReportScopeColumns,
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.Sql("""
                CREATE FUNCTION clinic_security.monthly_report_worker() RETURNS boolean LANGUAGE sql STABLE
                SET search_path = pg_catalog AS $$
                    SELECT pg_has_role(session_user, 'meddentist_worker', 'member')
                        AND clinic_security.value('purpose') = 'monthly-report-issuance'
                $$;
                REVOKE ALL ON FUNCTION clinic_security.monthly_report_worker() FROM PUBLIC;
                GRANT EXECUTE ON FUNCTION clinic_security.monthly_report_worker() TO meddentist_runtime;

                ALTER TABLE public.monthly_financial_reports ENABLE ROW LEVEL SECURITY;
                ALTER TABLE public.monthly_financial_reports FORCE ROW LEVEL SECURITY;
                GRANT SELECT, INSERT ON public.monthly_financial_reports TO meddentist_runtime;
                CREATE POLICY monthly_report_read ON public.monthly_financial_reports FOR SELECT TO meddentist_runtime
                    USING (clinic_security.monthly_report_worker() OR (clinic_security.permission('Reports.Financial') AND
                        (("BranchId" IS NOT NULL AND clinic_security.member_of("TenantId")) OR clinic_security.branch_access("TenantId"))));
                CREATE POLICY monthly_report_issue ON public.monthly_financial_reports FOR INSERT TO meddentist_runtime
                    WITH CHECK (clinic_security.monthly_report_worker());

                DO $$
                DECLARE report_table text;
                BEGIN
                    FOREACH report_table IN ARRAY ARRAY['financial_categories','revenues','payments','expenses',
                        'doctor_compensation_costs','financial_transactions','doctor_profiles','treatments','lab_vendors','lab_settlements']
                    LOOP
                        EXECUTE format('CREATE POLICY monthly_report_source ON public.%I FOR SELECT TO meddentist_runtime
                            USING (clinic_security.monthly_report_worker())', report_table);
                    END LOOP;
                END $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$
                DECLARE report_table text;
                BEGIN
                    FOREACH report_table IN ARRAY ARRAY['financial_categories','revenues','payments','expenses',
                        'doctor_compensation_costs','financial_transactions','doctor_profiles','treatments','lab_vendors','lab_settlements']
                    LOOP
                        EXECUTE format('DROP POLICY monthly_report_source ON public.%I', report_table);
                    END LOOP;
                END $$;
                """);

            migrationBuilder.DropTable(
                name: "monthly_financial_reports");
            migrationBuilder.Sql("DROP FUNCTION clinic_security.monthly_report_worker();");
        }
    }
}
