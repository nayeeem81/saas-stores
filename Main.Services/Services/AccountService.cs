using DataTransferModel;
using Main.Common;
using Main.Infrastructure.ICrosscuttingServices;
using Main.IRepository;
using Main.Model.Identity;
using Microsoft.AspNetCore.Identity;
namespace Main.Services;

public class AccountService: IAccountService
{
    private readonly IApplicationUserRepository _userRepository;
    private readonly ITenantRepository _tenantRepository;
    private readonly ITenantUserRepository _tenantUserRepository;
    private readonly ITenantProvisioningService _tenantProvisioningService;
    private readonly IThemeRepository _themeRepository;
    private readonly IPageRepository _pageRepository;

    public AccountService (IApplicationUserRepository userRepository,ITenantRepository tenantRepository,ITenantUserRepository tenantUserRepository,ITenantProvisioningService tenantProvisioningService,IThemeRepository themeRepository,IPageRepository pageRepository)
    {
        _userRepository = userRepository;
        _tenantRepository = tenantRepository;
        _tenantUserRepository = tenantUserRepository;
        _tenantProvisioningService = tenantProvisioningService;
        _themeRepository = themeRepository;
        _pageRepository = pageRepository;
    }

    public async Task<ApplicationUserDataModel?> GetApplicationUser (string email)
    {
        ApplicationUser? applicationUser
        = await _userRepository.FindByEmailAsync ( email );

        if ( applicationUser == null )
        {
            return null;
        }

        ApplicationUserDataModel? applicationUserDataModel = new ()
        {
            Id = applicationUser.Id!,
            UserName = applicationUser.UserName,
            Email = applicationUser.Email,
            IsEmailConfirmed = applicationUser.EmailConfirmed
        };

        return applicationUserDataModel;
    }

    public async Task<IdentityResult> CreateApplicationUserAccount (UserAccountDataModel userAccountDataModel)
    {
        ApplicationUser userIdentityEntity = CreateApplicationUser(userAccountDataModel);

        _ = await
        _userRepository.CreateAsync (userIdentityEntity,userAccountDataModel.Password);

        _ = await _userRepository.AddToRoleAsync (userIdentityEntity.Email!);

        Tenant tenant = new()
        {
            TenantName = userAccountDataModel.TenantName,
            HostType = HostType.Subdomain,
            Host = userAccountDataModel.UserName!.Trim().ToLowerInvariant(),
            StoreType = StoreType.FineCollections ,
            IsActive = true
        };

        Tenant? tenantEntity = await _tenantRepository.CreateTenantAsync(tenant);

        TenantUserRole tenantUser = new()
        {
            TenantId = tenantEntity?.TenantId ?? Guid.Empty,
            UserId = userIdentityEntity.Id,
            TenantRole = "Admin",
            IsActive = true
        };

        _ = await _tenantUserRepository.AddAsync (tenantUser);

        if ( tenantEntity != null && tenantEntity.TenantId != Guid.Empty )
        {
            _ = await _themeRepository.GetTenantThemeAsync (tenantEntity.TenantId);
            _ = await _pageRepository.SeedDefaultPagesForTenantAsync (tenantEntity.TenantId);
        }




        return IdentityResult.Success;
    }


    public async Task<ApplicationUserDataModel?> GetApplicationUser
    (string email,Guid tenantId)
    {
        ApplicationUser? applicationUser
        = await _userRepository.FindByEmailAsync ( email );

        if ( applicationUser == null )
        {
            return null;
        }

        TenantUserRole? tenantUser =
        await _tenantUserRepository.GetByUserIdAsync(applicationUser?.Id!, tenantId);

        if ( tenantUser == null )
        {
            return null;
        }

        ApplicationUserDataModel? applicationUserDataModel
        = new ()
        {
            Id = applicationUser?.Id!,
            UserName = applicationUser?.UserName,
            Email = applicationUser?.Email,
            MyTenantId = tenantUser.TenantId ,

        };

        return applicationUserDataModel;
    }

    public async Task<SignInResult> AuthenticateUser (string email,string password)
    {
        bool result = await _userRepository.PasswordSignInAsync (email, password);

        return result ? SignInResult.Success : SignInResult.Failed;
    }

    public async Task<bool> ChangePasswordAsync (string email,string password,string rePassword)
    {
        bool result = await _userRepository.ChangePasswordAsync(email, password, rePassword);

        return result;
    }

    public async Task<string> GetEmailVerifyToken (string email)
    {
        string? code = await _userRepository.GenerateEmailConfirmationTokenAsync (email);
        return string.IsNullOrEmpty (code) ? "" : code;
    }

    public async Task<ApplicationUserDataModel?> FindByEmailAsync (string email)
    {
        ApplicationUser?  applicationUser
            = await _userRepository.FindByEmailAsync ( email );

        if ( applicationUser == null )
        {
            return null;
        }

        ApplicationUserDataModel? applicationUserDataModel = new ()
        {
            Id = applicationUser.Id,
            UserName = applicationUser.UserName,
            Email = applicationUser.Email
        };

        return applicationUserDataModel;
    }

    public async Task<bool> CompleteEmailVerification (string email,string token)
    {
        var userIdentity = await _userRepository.FindByEmailAsync(email);

        if ( userIdentity != null )
        {
            bool result = await _userRepository.ConfirmEmailAsync(email, token);

            if ( result && !string.IsNullOrWhiteSpace (userIdentity.Id) )
            {
                var ownedTenant = await _tenantUserRepository.GetOwnedTenantByUserIdAsync(userIdentity.Id);

                if ( ownedTenant != null && !string.IsNullOrWhiteSpace (ownedTenant.Host) )
                {
                    _ = await _tenantProvisioningService.ProvisionTenantAsync (
                        ownedTenant.Host,
                        ownedTenant.TenantId.ToString ());
                }
            }

            return result;
        }

        return false;
    }


    public async Task<string> GetTenantUserRoleClaim (string email,Guid tenantId)
    {
        string tenantRole = await _userRepository.GetTenantRolesAsync (email, tenantId);

        return tenantRole;
    }

    private ApplicationUser CreateApplicationUser (UserAccountDataModel userAccountDataModel)
    {
        ApplicationUser userIdentity = new ()
        {
            Email = userAccountDataModel.Email,
            PhoneNumber = userAccountDataModel.PhoneNumber,
            NormalizedUserName = userAccountDataModel.UserName.ToUpperInvariant(),
            UserName = userAccountDataModel.UserName
        };

        return userIdentity;
    }

    public async Task<bool> UnlockUser (string userId)
    {
        var user = await _userRepository.FindByNameIdAsync(userId);

        if ( user == null )
        {
            return false;
        }

        var result = await _userRepository.SetLockoutEndDateAsync(user!.Email!);

        if ( result )
        {
            return true;
        }

        bool resetResult = await _userRepository.ResetAccessFailedCountAsync(user!.Email!);

        return resetResult;
    }

    public async Task<List<ApplicationUserDataModel>?> Users ()
    {
        List<ApplicationUser?>? identityUsers =
            await _userRepository.ApplicationUsers();

        var identityUserDataModel = identityUsers?.Select(u => new ApplicationUserDataModel
        {
            Id = u?.Id!,
            UserName = u?.UserName!,
            LockoutEnd = u?.LockoutEnd!
        }).ToList<ApplicationUserDataModel>();

        return identityUserDataModel;
    }

    public async Task<bool> IsEmailConfirmedAsync (string email)
    {
        return await _userRepository.IsEmailConfirmedAsync (email);
    }

    public async Task<bool> PasswordSignInAsync
    (string email,string password)
    {
        var result = await _userRepository.PasswordSignInAsync (email,password);

        return result;
    }

    public async Task<string> GeneratePasswordResetTokenAsync (string email)
    {
        string token = await _userRepository.GeneratePasswordResetTokenAsync(email);
        return token;
    }

    public async Task<bool> ResetPasswordAsync (string email,string token,string confirmPassword)
    {
        bool result = await _userRepository.ResetPasswordAsync (email, token, confirmPassword);

        return result;
    }

    public async Task<Tenant?> GetOwnedTenantByUserIdAsync (string userId)
    {
        if ( string.IsNullOrWhiteSpace (userId) )
        {
            return null;
        }

        return await _tenantUserRepository.GetOwnedTenantByUserIdAsync (userId);
    }

}

