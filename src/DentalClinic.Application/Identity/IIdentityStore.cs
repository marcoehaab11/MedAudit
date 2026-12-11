using DentalClinic.Application.Identity.Models;
using DentalClinic.Application.Tenants.Models;
using DentalClinic.Domain.Identity;
using DentalClinic.Domain.Doctors;
using DentalClinic.Domain.Platform;
using DentalClinic.Domain.Tenancy;

namespace DentalClinic.Application.Identity;

public interface IIdentityStore
{
    Task<IIdentityTransaction> BeginTransactionAsync(CancellationToken cancellationToken);
    Task<PagedResult<UserListItem>> SearchUsersAsync(UserSearchQuery query, CancellationToken cancellationToken);
    Task<PagedResult<UserListItem>> SearchUsersForTenantAsync(Guid tenantId, UserSearchQuery query, CancellationToken cancellationToken);
    Task<UserDetails?> GetUserAsync(Guid userId, CancellationToken cancellationToken);
    Task<ClinicUser?> FindUserAsync(Guid userId, CancellationToken cancellationToken);
    Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken cancellationToken);
    Task<bool> ClinicEmailExistsAsync(string normalizedEmail, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<TenantRole>> GetRolesAsync(CancellationToken cancellationToken);
    Task<RoleDetails?> GetRoleDetailsAsync(Guid roleId, CancellationToken cancellationToken);
    Task<TenantRole?> FindRoleAsync(Guid roleId, CancellationToken cancellationToken);
    Task<TenantRole?> FindRoleByNameAsync(Guid tenantId, string normalizedName, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<TenantRole>> FindRolesAsync(IReadOnlyCollection<Guid> roleIds, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<string>> GetEffectivePermissionsAsync(Guid userId, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<string>> GetRolePermissionsAsync(Guid roleId, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<RolePermissionGrant>> GetRolePermissionEntitiesAsync(Guid roleId, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<UserRoleAssignment>> GetUserRoleAssignmentsAsync(Guid userId, CancellationToken cancellationToken);
    Task<UserPermissionProfile?> GetUserPermissionProfileAsync(Guid userId, CancellationToken cancellationToken);
    void AddUserPermissionProfile(UserPermissionProfile profile);
    void RemoveUserPermissionProfile(UserPermissionProfile profile);
    Task<InvitationAccount?> FindInvitationAsync(string tokenHash, CancellationToken cancellationToken);
    Task<AdminInvitation?> FindPendingInvitationForUserAsync(Guid userId, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<LoginAccount>> FindLoginAccountsAsync(string normalizedEmail, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<LoginAccount>> FindMembershipsAsync(Guid identityUserId, CancellationToken cancellationToken);
    Task<LoginAccount?> FindMembershipAsync(Guid tenantId, Guid membershipId, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<string>> GetRoleNamesForUserAsync(Guid tenantId, Guid userId, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<string>> GetEffectivePermissionsForUserAsync(Guid tenantId, Guid userId, CancellationToken cancellationToken);
    Task<bool> DoctorProfileExistsForUserAsync(Guid clinicUserId, CancellationToken cancellationToken);
    void AddUser(ClinicUser user);
    void AddDoctorProfile(DoctorProfile profile);
    void AddDoctorCompensation(DoctorCompensation compensation);
    Task<string> ClinicTimeZoneAsync(CancellationToken token);
    void AddRole(TenantRole role);
    void AddRolePermission(RolePermissionGrant permission);
    void AddUserRole(UserRoleAssignment assignment);
    void AddInvitation(AdminInvitation invitation);
    void AddAudit(PlatformAuditLog audit);
    void RemoveRolePermission(RolePermissionGrant permission);
    void RemoveUserRole(UserRoleAssignment assignment);
    Task SaveChangesAsync(CancellationToken cancellationToken);
    Task SaveForTenantAsync(Guid tenantId, CancellationToken cancellationToken);
    Task SaveAcceptedInvitationAsync(Guid tenantId, Guid invitationId, CancellationToken cancellationToken);
}
