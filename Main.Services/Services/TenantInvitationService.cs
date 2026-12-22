using Main.Common;
using Main.Infrastructure;
using Main.Infrastructure.ICrosscuttingServices;
using Main.IRepository;
using Main.Model.Identity;
using Microsoft.Extensions.Configuration;

namespace Main.Services;

public class TenantInvitationService: ITenantInvitationService
{
    private readonly IApplicationUserRepository _userRepository;
    private readonly ITenantInvitationRepository _invitationRepository;
    private readonly ITenantUserRepository _tenantUserRepository;
    private readonly ITenantRepository _tenantRepository;
    private readonly IEmailSenderService _emailSender;
    private readonly ITenantSetter _tenantSetter;
    private readonly IConfiguration _configuration;

    public TenantInvitationService (
        IApplicationUserRepository userRepository,
        ITenantInvitationRepository invitationRepository,
        ITenantUserRepository tenantUserRepository,
        IEmailSenderService emailSender,
        ITenantRepository tenantRepository,
        ITenantSetter tenantSetter,
        IConfiguration configuration)
    {
        _userRepository = userRepository;
        _invitationRepository = invitationRepository;
        _tenantUserRepository = tenantUserRepository;
        _emailSender = emailSender;
        _tenantRepository = tenantRepository;
        _tenantSetter = tenantSetter;
        _configuration = configuration;
    }

    public async Task<string> InviteUserAsync (Guid tenantId,string email,string tenantRole,string invitedByUserId,CancellationToken ct = default)
    {
        Tenant? tenant = await _tenantRepository.GetTenantByIdAsync(tenantId);
        if ( tenant is null || string.IsNullOrWhiteSpace (tenant.Host) )
        {
            return "Invalid tenant";
        }

        email = email.Trim ().ToLowerInvariant ();

        var existing = await _invitationRepository.GetByEmailAndTenantAsync(tenantId, email, ct);
        if ( existing is { Status: InvitationStatus.Pending } && existing.ExpiresOn > DateTime.UtcNow )
        {
            return "Invitation already pending";
        }

        // Build full host (append RootDomain if Host is a subdomain slug like "tenant1")
        var configuredRoot = _configuration.GetValue<string>("Tenancy:RootDomain");
        var rootDomain = string.IsNullOrWhiteSpace(configuredRoot) ? "tenetors.com" : configuredRoot.Trim().ToLowerInvariant();
        var fullHost = tenant.Host.Contains('.')
            ? tenant.Host.Trim().ToLowerInvariant()
            : $"{tenant.Host.Trim().ToLowerInvariant()}.{rootDomain}";

        var token = Guid.NewGuid().ToString("N");
        var invitation = new TenantInvitation
        {
            InviteId = Guid.NewGuid(),
            TenantId = tenantId,
            Email = email,
            InvitedByUserId = invitedByUserId,
            TenantRole = tenantRole,
            Token = token,
            Status = InvitationStatus.Pending,
            ExpiresOn = DateTime.UtcNow.AddDays(7)
        };

        _ = await _invitationRepository.AddAsync (invitation,ct);

        var acceptUrl = $"https://{fullHost}/account/accept-invitation?token={token}";
        var emailBody = InvitationEmailTemplate.BuildInvitationEmail(
            recipientEmail: email,
            inviterName: "Tenant Admin",
            tenantName: tenant.TenantName ?? "Your Tenant",
            acceptUrl: acceptUrl);

        await _emailSender.SendEmailAsync (email,$"You're invited to join {tenant.TenantName}",emailBody,ct);

        return "Invitation sent";
    }

    public async Task<bool> AcceptInvitationAsync (string token,string? fullName,string? password = null,CancellationToken ct = default)
    {
        var invitation = await _invitationRepository.GetByTokenAsync(token, ct);

        if ( invitation is null
            || invitation.Status != InvitationStatus.Pending
            || invitation.ExpiresOn < DateTime.UtcNow )
        {
            return false;
        }

        // Enforce strict tenant isolation: token must be accepted on the invited tenant's host
        if ( _tenantSetter.ResolvedTenantId != Guid.Empty && invitation.TenantId != _tenantSetter.ResolvedTenantId )
        {
            return false;
        }

        var normalizedEmail = invitation.Email.Trim().ToLowerInvariant();
        var user = await _userRepository.FindByEmailAsync(normalizedEmail);

        if ( user is null )
        {
            user = new ApplicationUser
            {
                UserName = normalizedEmail,
                NormalizedUserName = normalizedEmail.ToUpperInvariant (),
                Email = normalizedEmail,
                NormalizedEmail = normalizedEmail.ToUpperInvariant (),
                EmailConfirmed = true
            };

            _ = await _userRepository.CreateAsync (user,password ?? "Msainc@1nm");
            _ = await _userRepository.AddToRoleAsync (user.Email);
        }

        bool alreadyMember = await _tenantUserRepository.ExistsAsync(invitation.TenantId, user.Id);

        if ( !alreadyMember )
        {
            _ = await _tenantUserRepository.AddAsync (new TenantUserRole
            {
                UserId = user.Id,
                TenantRole = invitation.TenantRole ?? "ContentManager",
                TenantId = invitation.TenantId,
                IsActive = true
            });
        }

        invitation.Status = InvitationStatus.Accepted;
        invitation.AcceptedOn = DateTime.UtcNow;

        _ = await _invitationRepository.UpdateAsync (invitation,ct);

        return true;
    }
}
