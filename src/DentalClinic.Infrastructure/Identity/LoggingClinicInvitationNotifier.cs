using DentalClinic.Application.Tenants;
using DentalClinic.Infrastructure.Persistence;
using DentalClinic.Infrastructure.Services;
using Microsoft.Extensions.Logging;
using System.Net;

namespace DentalClinic.Infrastructure.Identity;

internal sealed class LoggingClinicInvitationNotifier(
    ILogger<LoggingClinicInvitationNotifier> logger,
    ApplicationDbContext context,
    PlatformMailService mail) : IClinicInvitationNotifier
{
    private static readonly Action<ILogger, Guid, DateTimeOffset, Exception?> LogInvitationPrepared =
        LoggerMessage.Define<Guid, DateTimeOffset>(
            LogLevel.Information,
            new EventId(3000, "AdminInvitationPrepared"),
            "Admin invitation {InvitationId} is ready for delivery and expires at {ExpiresAt}");

    public Task SendAsync(
        Guid invitationId,
        string email,
        string token,
        DateTimeOffset expiresAt,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        LogInvitationPrepared(logger, invitationId, expiresAt, null);
        return Task.CompletedTask;
    }

    public async Task SendBranchInvitationAsync(Guid invitationId, string email, string token, DateTimeOffset expiresAt,
        CancellationToken cancellationToken)
    {
        var appUrl = await mail.AppUrlAsync(publicApp: false, cancellationToken);
        var link = WebUtility.HtmlEncode($"{appUrl}/accept-invitation?token={Uri.EscapeDataString(token)}");
        using var access = context.Access.MailQueue();
        mail.Queue(email, "Planora | دعوة للانضمام إلى الفرع",
            $"""<p dir="rtl">تمت دعوتك للانضمام إلى فرع على Planora. <a href="{link}">قبول الدعوة</a></p><p dir="rtl">تنتهي الدعوة خلال 48 ساعة.</p>""",
            "BranchInvitation");
        await context.SaveChangesAsync(cancellationToken);
    }
}
