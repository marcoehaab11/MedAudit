namespace DentalClinic.Contracts.Identity;

public sealed record LoginRequest(string Email, string Password, Guid? PreferredTenantId = null);
public sealed record AcceptInvitationRequest(string Token, string Password, string ConfirmPassword);
public sealed record InspectInvitationRequest(string Token);
public sealed record CreateUserRequest(
    string DisplayName,
    string Email,
    string Password,
    string? Phone,
    IReadOnlyCollection<Guid> RoleIds,
    IReadOnlyCollection<string>? Permissions = null, string? DoctorSpecialty = null,
    decimal? DoctorCommission = null, int CommissionBasis = 0, decimal? DoctorDailyRate = null);
public sealed record InviteUserRequest(
    string DisplayName,
    string Email,
    string? Phone,
    IReadOnlyCollection<Guid> RoleIds,
    IReadOnlyCollection<string>? Permissions = null,
    bool ExistingAccountOnly = false);
public sealed record UpdateUserRequest(string DisplayName, string? Phone);
public sealed record AssignUserRolesRequest(IReadOnlyCollection<Guid> RoleIds);
public sealed record SetUserPermissionsRequest(IReadOnlyCollection<string>? Permissions);
public sealed record CreateRoleRequest(
    string Name,
    string Description,
    IReadOnlyCollection<string> Permissions);
public sealed record UpdateRoleRequest(string Name, string Description);
public sealed record UpdateRolePermissionsRequest(IReadOnlyCollection<string> Permissions);
