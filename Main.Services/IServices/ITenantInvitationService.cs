namespace Main.Services;

public interface ITenantInvitationService
{
    Task<string> InviteUserAsync (
        Guid tenantId,
        string email,
        string tenantRole,
        string invitedByUserId,
        CancellationToken ct = default);

    Task<bool> AcceptInvitationAsync (
        string token,
        string? fullName,
        string? password = null,
        CancellationToken ct = default);
}
