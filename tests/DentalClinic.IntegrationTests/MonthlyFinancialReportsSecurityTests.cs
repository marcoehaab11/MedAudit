using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.TestHost;
using Npgsql;

namespace DentalClinic.IntegrationTests;

public sealed partial class RowLevelSecurityTests
{
    [Fact]
    public async Task MonthlyArchiveRequiresFinancialPermissionAndCannotReadAnotherClinic()
    {
        var mainId = Guid.NewGuid();
        var consolidatedId = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        await using (var connection = new NpgsqlConnection(database.WorkerConnection))
        {
            await connection.OpenAsync();
            await using var insert = new NpgsqlCommand("""
                SELECT set_config('meddentist.purpose', 'monthly-report-issuance', false);
                INSERT INTO monthly_financial_reports
                    ("Id","TenantId","ClinicId","BranchId","BranchName","IncludedBranches","Month","IssuedAt","Currency","TotalsJson","Html","Pdf")
                VALUES
                    (@main,@clinic,@clinic,@clinic,'Clinic A',ARRAY[@clinic],DATE '2026-10-01',NOW(),'EGP','null','<h1>Clinic A</h1>',@pdf),
                    (@consolidated,@clinic,@clinic,NULL,NULL,ARRAY[@clinic],DATE '2026-10-01',NOW(),'EGP','null','<h1>All branches</h1>',@pdf),
                    (@other,@otherClinic,@otherClinic,@otherClinic,'Clinic B',ARRAY[@otherClinic],DATE '2026-10-01',NOW(),'EGP','null','<h1>Clinic B</h1>',@pdf)
                """, connection);
            insert.Parameters.AddWithValue("main", mainId);
            insert.Parameters.AddWithValue("consolidated", consolidatedId);
            insert.Parameters.AddWithValue("other", otherId);
            insert.Parameters.AddWithValue("clinic", database.TenantA);
            insert.Parameters.AddWithValue("otherClinic", database.TenantB);
            insert.Parameters.AddWithValue("pdf", "%PDF-1.7 test"u8.ToArray());
            await insert.ExecuteNonQueryAsync();

            await using var update = new NpgsqlCommand("""
                UPDATE monthly_financial_reports SET "Html" = 'changed'
                """, connection);
            var error = await Assert.ThrowsAsync<PostgresException>(() => update.ExecuteNonQueryAsync());
            Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, error.SqlState);
        }

        await using var app = await database.HttpAppAsync();
        using var client = app.GetTestClient();
        const string archive = "/api/reports/monthly";
        using var anonymous = await client.GetAsync(archive);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        var staff = await LoginAsync(client, database.MemberA);
        using var denied = await ReadWithSessionAsync(archive, staff);
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);

        var admin = await LoginAsync(client, database.AdminA);
        using var filtered = await ReadWithSessionAsync(archive + "?year=2026&month=10&branch=all", admin);
        Assert.Equal(HttpStatusCode.OK, filtered.StatusCode);
        var page = await filtered.Content.ReadFromJsonAsync<JsonElement>();
        var entry = Assert.Single(page.GetProperty("items").EnumerateArray());
        Assert.Equal(consolidatedId, entry.GetProperty("id").GetGuid());

        using var preview = await ReadWithSessionAsync($"{archive}/{mainId}/preview", admin);
        Assert.Equal("<h1>Clinic A</h1>", await preview.Content.ReadAsStringAsync());
        using var pdf = await ReadWithSessionAsync($"{archive}/{mainId}/pdf", admin);
        Assert.Equal("application/pdf", pdf.Content.Headers.ContentType?.MediaType);
        Assert.Equal("%PDF-1.7 test", await pdf.Content.ReadAsStringAsync());
        using var foreign = await ReadWithSessionAsync($"{archive}/{otherId}/pdf", admin);
        Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);

        async Task<HttpResponseMessage> ReadWithSessionAsync(string path, string cookie)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, path);
            request.Headers.Add("Cookie", cookie);
            return await client.SendAsync(request);
        }
    }
}
