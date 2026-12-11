using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DentalClinic.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ApprovedDoctorWorkDays : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE doctor_compensations DROP CONSTRAINT "CK_doctor_compensations_values";
                ALTER TABLE doctor_compensations ADD CONSTRAINT "CK_doctor_compensations_values" CHECK (
                    ("CompensationType" = 1 AND "FixedAmount" > 0 AND COALESCE("Percentage", 0) = 0) OR
                    ("CompensationType" = 2 AND "Percentage" > 0 AND "Percentage" <= 100 AND COALESCE("FixedAmount", 0) = 0) OR
                    ("CompensationType" = 3 AND "FixedAmount" > 0 AND "Percentage" > 0 AND "Percentage" <= 100) OR
                    ("CompensationType" = 4 AND "FixedAmount" IS NOT NULL AND "FixedAmount" > 0 AND
                        "Percentage" IS NOT NULL AND "Percentage" > 0 AND "Percentage" <= 100));
                """);
            migrationBuilder.AlterColumn<Guid>(
                name: "TreatmentId",
                table: "doctor_compensation_costs",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<Guid>(
                name: "ApprovedByUserId",
                table: "doctor_compensation_costs",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "WorkDate",
                table: "doctor_compensation_costs",
                type: "date",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_doctor_costs_approved_work_day",
                table: "doctor_compensation_costs",
                columns: ["TenantId", "DoctorProfileId", "WorkDate"],
                unique: true,
                filter: "\"WorkDate\" IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_doctor_compensation_cost_source",
                table: "doctor_compensation_costs",
                sql: "(\"TreatmentId\" IS NOT NULL AND \"WorkDate\" IS NULL AND \"ApprovedByUserId\" IS NULL) OR (\"TreatmentId\" IS NULL AND \"PaymentId\" IS NULL AND \"WorkDate\" IS NOT NULL AND \"ApprovedByUserId\" IS NOT NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM doctor_compensation_costs WHERE "WorkDate" IS NOT NULL)
                        OR EXISTS (SELECT 1 FROM doctor_compensations WHERE "CompensationType" = 4) THEN
                        RAISE EXCEPTION 'Resolve recorded work days and daily rate rules before rolling back this migration.';
                    END IF;
                END $$;
                ALTER TABLE doctor_compensations DROP CONSTRAINT "CK_doctor_compensations_values";
                ALTER TABLE doctor_compensations ADD CONSTRAINT "CK_doctor_compensations_values" CHECK (
                    ("CompensationType" = 1 AND "FixedAmount" > 0 AND COALESCE("Percentage", 0) = 0) OR
                    ("CompensationType" = 2 AND "Percentage" > 0 AND "Percentage" <= 100 AND COALESCE("FixedAmount", 0) = 0) OR
                    ("CompensationType" = 3 AND "FixedAmount" > 0 AND "Percentage" > 0 AND "Percentage" <= 100));
                """);
            migrationBuilder.DropIndex(
                name: "IX_doctor_costs_approved_work_day",
                table: "doctor_compensation_costs");

            migrationBuilder.DropCheckConstraint(
                name: "CK_doctor_compensation_cost_source",
                table: "doctor_compensation_costs");

            migrationBuilder.DropColumn(
                name: "ApprovedByUserId",
                table: "doctor_compensation_costs");

            migrationBuilder.DropColumn(
                name: "WorkDate",
                table: "doctor_compensation_costs");

            migrationBuilder.AlterColumn<Guid>(
                name: "TreatmentId",
                table: "doctor_compensation_costs",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);
        }
    }
}
