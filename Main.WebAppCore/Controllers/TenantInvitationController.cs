using Main.Infrastructure;
using Main.Services;
using Main.WebAppCore.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Main.WebAppCore.Controllers;

public class TenantInvitationController: BaseController
{
    private readonly ITenantInvitationService _invitationService;
    private readonly ITenantSetter _tenantSetter;

    public TenantInvitationController (ITenantInvitationService invitationService,ITenantSetter tenantSetter)
    {
        _invitationService = invitationService;
        _tenantSetter = tenantSetter;
    }

    [Authorize (Policy = "TenantAdmin")]
    [HttpGet]
    public IActionResult Invite ()
        => View (new InviteUserViewModel ());

    [Authorize (Policy = "TenantAdmin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Invite (InviteUserViewModel model)
    {
        if ( !ModelState.IsValid )
        {
            return View (model);
        }

        if ( _tenantSetter.HttpContextTenantId == Guid.Empty
            || _tenantSetter.HttpContextTenantId != _tenantSetter.ResolvedTenantId )
        {
            return Forbid ();
        }

        var invitedByUserId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? string.Empty;

        var result = await _invitationService.InviteUserAsync(
            _tenantSetter.ResolvedTenantId,
            model.Email,
            model.TenantRole,
            invitedByUserId);

        TempData["Message"] = result;
        return RedirectToAction (nameof (Invite));
    }

    [AllowAnonymous]
    [HttpGet ("account/accept-invitation")]
    public IActionResult AcceptInvitation (string token)
        => View (new AcceptInvitationViewModel { Token = token });

    [AllowAnonymous]
    [HttpPost ("account/accept-invitation")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AcceptInvitation (AcceptInvitationViewModel model)
    {
        if ( !ModelState.IsValid )
        {
            return View (model);
        }

        var ok = await _invitationService.AcceptInvitationAsync(model.Token, model.FullName);
        if ( !ok )
        {
            ModelState.AddModelError (string.Empty,"Invitation is invalid or expired.");
            return View (model);
        }

        return RedirectToAction ("Login","Auth");
    }
}
