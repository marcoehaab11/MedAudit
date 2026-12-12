using System.Security.Cryptography;
using System.Text.Json;
using DentalClinic.Application.Identity;

namespace DentalClinic.Infrastructure.Identity;

public sealed record DesktopLicense(Guid ClinicId, Guid InstallationId, DateTimeOffset StartsAt, DateTimeOffset ExpiresAt)
    : IClinicEntitlement
{
    private const int MaximumEnvelopeLength = 2048;

    public bool Allows(Guid clinicId, DateTimeOffset at) => clinicId == ClinicId && StartsAt <= at && at < ExpiresAt;

    public byte[] Sign(ECDsa key)
    {
        if (!IsValid || key.KeySize != 256)
            throw new InvalidOperationException("Desktop licensing requires a valid entitlement and a 256-bit signing key.");
        var payload = JsonSerializer.SerializeToUtf8Bytes(new SignedPayload(1, ClinicId, InstallationId, StartsAt, ExpiresAt));
        return JsonSerializer.SerializeToUtf8Bytes(new Envelope(payload, key.SignData(payload, HashAlgorithmName.SHA256)));
    }

    public static DesktopLicense? Verify(ReadOnlySpan<byte> document, ECDsa key, Guid installationId)
    {
        if (document.Length > MaximumEnvelopeLength || key.KeySize != 256)
            return null;

        try
        {
            var envelope = JsonSerializer.Deserialize<Envelope>(document);
            if (envelope is not { Payload.Length: > 0, Signature.Length: 64 } ||
                !key.VerifyData(envelope.Payload, envelope.Signature, HashAlgorithmName.SHA256))
                return null;

            var payload = JsonSerializer.Deserialize<SignedPayload>(envelope.Payload);
            if (payload is not { Version: 1 } || payload.InstallationId != installationId)
                return null;

            var license = new DesktopLicense(payload.ClinicId, payload.InstallationId, payload.StartsAt, payload.ExpiresAt);
            return license.IsValid ? license : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static DesktopLicense? Load(string licensePath, string publicKeyPath, Guid installationId)
    {
        using var file = File.OpenRead(licensePath);
        if (file.Length is <= 0 or > MaximumEnvelopeLength)
            return null;

        var document = new byte[(int)file.Length];
        file.ReadExactly(document);
        using var key = ECDsa.Create();
        key.ImportFromPem(File.ReadAllText(publicKeyPath));
        return Verify(document, key, installationId);
    }

    private bool IsValid => ClinicId != Guid.Empty && InstallationId != Guid.Empty && StartsAt < ExpiresAt;

    private sealed record SignedPayload(int Version, Guid ClinicId, Guid InstallationId, DateTimeOffset StartsAt, DateTimeOffset ExpiresAt);
    private sealed record Envelope(byte[] Payload, byte[] Signature);
}
