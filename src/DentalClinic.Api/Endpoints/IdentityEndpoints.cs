using IAuthenticationService = DentalClinic.Application.Identity.IAuthenticationService;
using Microsoft.AspNetCore.Authentication;
using DentalClinic.Application.Identity;
using DentalClinic.Application.Identity.Models;
using DentalClinic.Contracts.Identity;
using DentalClinic.Infrastructure.Identity;
using DentalClinic.Application.Tenants.Models;
using DentalClinic.Domain.Identity;
using DentalClinic.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DentalClinic.Api.Endpoints;

internal static class IdentityEndpoints
{
    public static IEndpointRouteBuilder MapIdentityEndpoints(this IEndpointRouteBuilder endpoints, bool enableEmailInvitations = true)
    {
        var auth = endpoints.MapGroup("/api/auth");
        auth.MapPost("/login", LoginAsync).AllowAnonymous().AddEndpointFilter(new DatabaseAccessFilter("identity"));
        auth.MapGet("/session", (HttpContext context, ClinicSessionService sessions) => sessions.ReadAsync(context))
            .AddEndpointFilter(new DatabaseAccessFilter("identity"));
        auth.MapPost("/logout", async (HttpContext context) =>
        {
            await context.SignOutAsync(VerifiedSessionEvents.ClinicScheme);
            return Results.NoContent();
        });
        auth.MapGet("/page-access", async (HttpContext context, IPermissionService permissions, CancellationToken token) =>
        {
            var page = ClinicPageAccess.RequiredPermission(context.Request.Headers["X-Original-URI"].ToString());
            if (page is null) return Results.StatusCode(403);
            if (page.Length > 0 && !await permissions.HasPermissionAsync(page, token)) return Results.StatusCode(403);
            return Results.NoContent();
        });
        endpoints.MapPost("/api/auth/switch-clinic", SwitchClinicAsync)
            .RequireAuthorization(AuthConstants.TenantMemberPolicy).AddEndpointFilter(new DatabaseAccessFilter("identity"));
        endpoints.MapGet("/api/auth/clinics", async (IAuthenticationService service, ICurrentTenant tenant, ICurrentUser user, CancellationToken token) =>
            await service.GetClinicsAsync(tenant.RequireTenantId(), user.UserId!.Value, token))
            .RequireAuthorization(AuthConstants.TenantMemberPolicy).AddEndpointFilter(new DatabaseAccessFilter("identity"));
        if (enableEmailInvitations)
        {
            auth.MapPost("/invitations/inspect", InspectInvitationAsync).AllowAnonymous().AddEndpointFilter(new DatabaseAccessFilter("identity"));
            auth.MapPost("/invitations/accept", AcceptInvitationAsync).AllowAnonymous().AddEndpointFilter(new DatabaseAccessFilter("identity"));
        }
        endpoints.MapGet("/api/auth/permissions", async (IIdentityStore store, ICurrentTenant tenant, ICurrentUser user, CancellationToken token) =>
            await store.GetEffectivePermissionsForUserAsync(tenant.RequireTenantId(), user.UserId!.Value, token))
            .RequireAuthorization(AuthConstants.TenantMemberPolicy);

        var users = endpoints.MapGroup("/api/users")
            .RequireAuthorization(AuthConstants.TenantMemberPolicy);
        users.MapGet("/", SearchUsersAsync).RequireAuthorization(Permissions.UsersView);
        users.MapGet("/{id:guid}", GetUserAsync).RequireAuthorization(Permissions.UsersView);
        users.MapPost("/", CreateUserAsync).RequireAuthorization(Permissions.UsersCreate);
        if (enableEmailInvitations)
            users.MapPost("/invitations", InviteUserAsync).RequireAuthorization(Permissions.UsersCreate);
        users.MapPut("/{id:guid}", UpdateUserAsync).RequireAuthorization(Permissions.UsersEdit);
        users.MapPost("/{id:guid}/activate", ActivateUserAsync).RequireAuthorization(Permissions.UsersActivate);
        users.MapPost("/{id:guid}/deactivate", DeactivateUserAsync).RequireAuthorization(Permissions.UsersDeactivate);
        users.MapPut("/{id:guid}/roles", AssignRolesAsync).RequireAuthorization(Permissions.UsersManageRoles);
        users.MapPut("/{id:guid}/permissions", SetUserPermissionsAsync).RequireAuthorization(Permissions.UsersManageRoles);

        var roles = endpoints.MapGroup("/api/roles")
            .RequireAuthorization(AuthConstants.TenantMemberPolicy);
        roles.MapGet("/", GetRolesAsync).RequireAuthorization(Permissions.UsersView);
        roles.MapGet("/permission-catalog", () => Permissions.All.Order(StringComparer.Ordinal).ToArray()).RequireAuthorization(Permissions.UsersManageRoles);
        roles.MapGet("/{id:guid}", GetRoleAsync).RequireAuthorization(Permissions.UsersView);
        roles.MapPost("/", CreateRoleAsync).RequireAuthorization(Permissions.UsersManageRoles);
        roles.MapPut("/{id:guid}", UpdateRoleAsync).RequireAuthorization(Permissions.UsersManageRoles);
        roles.MapPut("/{id:guid}/permissions", UpdateRolePermissionsAsync)
            .RequireAuthorization(Permissions.UsersManageRoles);
        return endpoints;
    }

    private static async Task<IResult> LoginAsync(
        LoginRequest request,
        HttpContext context,
        ClinicSessionService sessions,
        IAuthenticationService service,
        CancellationToken cancellationToken)
    {
        var result = await service.LoginAsync(new LoginCommand(request.Email, request.Password, request.PreferredTenantId), cancellationToken);
        if (result is null) return Results.Json(new { message = "Invalid email or password." }, statusCode: StatusCodes.Status401Unauthorized);
        await sessions.SignInAsync(context, result);
        return Results.Ok(result);
    }

    private sealed record SwitchClinicRequest(Guid TenantId);

    private static async Task<IResult> SwitchClinicAsync(
        SwitchClinicRequest request,
        HttpContext context,
        ClinicSessionService sessions,
        IAuthenticationService service,
        ICurrentTenant tenant,
        ICurrentUser user,
        CancellationToken cancellationToken)
    {
        var result = await service.SwitchClinicAsync(tenant.RequireTenantId(), user.UserId!.Value, request.TenantId, cancellationToken);
        if (result is null) return Results.Forbid();
        await sessions.SignInAsync(context, result);
        return Results.Ok(result);
    }

    private static Task<InvitationPreview> InspectInvitationAsync(
        InspectInvitationRequest request,
        IInvitationService service,
        CancellationToken cancellationToken) => service.InspectAsync(request.Token, cancellationToken);

    private static async Task<IResult> AcceptInvitationAsync(
        AcceptInvitationRequest request,
        IInvitationService service,
        CancellationToken cancellationToken) =>
        await service.AcceptAsync(
            new AcceptInvitationCommand(request.Token, request.Password, request.ConfirmPassword),
            cancellationToken)
            ? Results.Ok(new { activated = true })
            : Results.BadRequest(new { message = "The invitation cannot be accepted." });

    private static Task<PagedResult<UserListItem>> SearchUsersAsync(
        IUserManagementService service,
        string? search,
        Guid? roleId,
        UserStatus? status,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        service.SearchUsersAsync(new UserSearchQuery(search, roleId, status, page, pageSize), cancellationToken);

    private static async Task<IResult> GetUserAsync(
        Guid id,
        IUserManagementService service,
        CancellationToken cancellationToken) =>
        await service.GetUserAsync(id, cancellationToken) is { } user ? Results.Ok(user) : Results.NotFound();

    private static async Task<IResult> CreateUserAsync(
        CreateUserRequest request,
        IUserManagementService service,
        CancellationToken cancellationToken)
    {
        try
        {
            var id = await service.CreateUserAsync(new CreateUserCommand(
                request.DisplayName, request.Email, request.Password, request.Phone, request.RoleIds, request.Permissions,
                request.DoctorSpecialty, request.DoctorCommission, (DentalClinic.Domain.Doctors.CommissionBasis)request.CommissionBasis,
                request.DoctorDailyRate), cancellationToken);
            return Results.Created($"/api/users/{id:D}", new { id });
        }
        catch (DbUpdateException error) when (error.InnerException is PostgresException
        { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "UserNameIndex" })
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["Email"] = ["This email already has a Planora account."] });
        }
    }

    private static async Task<IResult> InviteUserAsync(
        InviteUserRequest request,
        IUserManagementService service,
        CancellationToken cancellationToken)
    {
        try
        {
            var id = await service.InviteUserAsync(new InviteUserCommand(
                request.DisplayName, request.Email, request.Phone, request.RoleIds, request.Permissions,
                request.ExistingAccountOnly), cancellationToken);
            return Results.Created($"/api/users/{id:D}", new { id });
        }
        catch (DbUpdateException error) when (error.InnerException is PostgresException
        { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "IX_clinic_users_TenantId_IdentityUserId" or "UserNameIndex" })
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["Email"] = ["This account already belongs to this branch or has an invitation."] });
        }
    }

    private static async Task<IResult> UpdateUserAsync(
        Guid id,
        UpdateUserRequest request,
        IUserManagementService service,
        CancellationToken cancellationToken) =>
        await service.UpdateUserAsync(new UpdateUserCommand(id, request.DisplayName, request.Phone), cancellationToken)
            ? Results.NoContent() : Results.NotFound();

    private static Task<IResult> ActivateUserAsync(
        Guid id,
        IUserManagementService service,
        CancellationToken cancellationToken) => SetActiveAsync(id, true, service, cancellationToken);

    private static Task<IResult> DeactivateUserAsync(
        Guid id,
        IUserManagementService service,
        CancellationToken cancellationToken) => SetActiveAsync(id, false, service, cancellationToken);

    private static async Task<IResult> SetActiveAsync(
        Guid id,
        bool active,
        IUserManagementService service,
        CancellationToken cancellationToken) =>
        await service.SetUserActiveAsync(id, active, cancellationToken) ? Results.NoContent() : Results.NotFound();

    private static async Task<IResult> AssignRolesAsync(
        Guid id,
        AssignUserRolesRequest request,
        IUserManagementService service,
        CancellationToken cancellationToken) =>
        await service.AssignRolesAsync(new AssignUserRolesCommand(id, request.RoleIds), cancellationToken)
            ? Results.NoContent() : Results.NotFound();

    private static async Task<IResult> SetUserPermissionsAsync(
        Guid id,
        SetUserPermissionsRequest request,
        IUserManagementService service,
        CancellationToken cancellationToken) =>
        await service.SetUserPermissionsAsync(new SetUserPermissionsCommand(id, request.Permissions), cancellationToken)
            ? Results.NoContent() : Results.NotFound();

    private static async Task<IReadOnlyCollection<RoleSummary>> GetRolesAsync(
        IUserManagementService service,
        CancellationToken cancellationToken) => await service.GetRolesAsync(cancellationToken);

    private static async Task<IResult> GetRoleAsync(
        Guid id,
        IUserManagementService service,
        CancellationToken cancellationToken) =>
        await service.GetRoleAsync(id, cancellationToken) is { } role ? Results.Ok(role) : Results.NotFound();

    private static async Task<IResult> CreateRoleAsync(
        CreateRoleRequest request,
        IUserManagementService service,
        CancellationToken cancellationToken)
    {
        var id = await service.CreateRoleAsync(
            new CreateRoleCommand(request.Name, request.Description, request.Permissions), cancellationToken);
        return Results.Created($"/api/roles/{id:D}", new { id });
    }

    private static async Task<IResult> UpdateRolePermissionsAsync(
        Guid id,
        UpdateRolePermissionsRequest request,
        IUserManagementService service,
        CancellationToken cancellationToken) =>
        await service.UpdateRolePermissionsAsync(
            new UpdateRolePermissionsCommand(id, request.Permissions), cancellationToken)
            ? Results.NoContent() : Results.NotFound();

    private static async Task<IResult> UpdateRoleAsync(
        Guid id,
        UpdateRoleRequest request,
        IUserManagementService service,
        CancellationToken cancellationToken) =>
        await service.UpdateRoleAsync(new UpdateRoleCommand(id, request.Name, request.Description), cancellationToken)
            ? Results.NoContent() : Results.NotFound();
}
