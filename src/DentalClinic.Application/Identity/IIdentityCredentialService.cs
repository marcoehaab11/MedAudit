namespace DentalClinic.Application.Identity;

public interface IIdentityCredentialService
{
    Task<IdentityAccountLink> CreateInvitedUserAsync(Guid tenantId, string email, CancellationToken cancellationToken);
    Task<IdentityAccountLink> LinkExistingUserAsync(Guid tenantId, string email, CancellationToken cancellationToken);
    Task<Guid> CreateUserWithPasswordAsync(Guid tenantId, string email, string password, CancellationToken cancellationToken);
    Task SetPasswordAsync(Guid tenantId, Guid userId, string password, CancellationToken cancellationToken);
    Task<bool> CheckPasswordAsync(Guid userId, string password, CancellationToken cancellationToken);
}
