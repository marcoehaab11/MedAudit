using System.Security.Cryptography;
using System.Text.Json;
using DentalClinic.Infrastructure.Identity;

namespace DentalClinic.UnitTests;

public sealed class DesktopLicenseTests
{
    [Fact]
    public void SignedLicenseIsRestrictedToItsInstallationClinicAndDates()
    {
        using var signingKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        using var publicKey = ECDsa.Create();
        publicKey.ImportFromPem(signingKey.ExportSubjectPublicKeyInfoPem());
        var start = new DateTimeOffset(2026, 12, 12, 0, 0, 0, TimeSpan.Zero);
        var license = new DesktopLicense(Guid.NewGuid(), Guid.NewGuid(), start, start.AddMonths(1));
        var document = license.Sign(signingKey);

        Assert.Null(DesktopLicense.Verify(document, publicKey, Guid.NewGuid()));
        var verified = Assert.IsType<DesktopLicense>(DesktopLicense.Verify(document, publicKey, license.InstallationId));
        Assert.True(verified.Allows(license.ClinicId, start));
        Assert.False(verified.Allows(Guid.NewGuid(), start));
        Assert.False(verified.Allows(license.ClinicId, start.AddSeconds(-1)));
        Assert.False(verified.Allows(license.ClinicId, license.ExpiresAt));
    }

    [Fact]
    public void ModifiedLicenseAndUntrustedSignaturesAreRejected()
    {
        using var signingKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        using var otherKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var now = DateTimeOffset.UtcNow;
        var license = new DesktopLicense(Guid.NewGuid(), Guid.NewGuid(), now, now.AddDays(30));
        var document = license.Sign(signingKey);
        using var original = JsonDocument.Parse(document);
        var payload = original.RootElement.GetProperty("Payload").GetBytesFromBase64();
        var signature = original.RootElement.GetProperty("Signature").GetBytesFromBase64();
        payload[^2] ^= 1;
        var changed = JsonSerializer.SerializeToUtf8Bytes(new { Payload = payload, Signature = signature });

        Assert.Null(DesktopLicense.Verify(document, otherKey, license.InstallationId));
        Assert.Null(DesktopLicense.Verify(changed, signingKey, license.InstallationId));
        Assert.Null(DesktopLicense.Verify("not JSON"u8, signingKey, license.InstallationId));
    }
}
