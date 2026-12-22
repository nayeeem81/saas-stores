using Main.Common;
using Main.Common.Models;
using Main.Model.Base;
using Main.Model.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Main.Infrastructure.DatabaseContext;

public class IdentityAppDbContext: IdentityDbContext<ApplicationUser>
{
    private readonly ITenantSetter _tenantSetter;

    public IdentityAppDbContext (DbContextOptions options) : base (options)
    {
    }

    public IdentityAppDbContext (DbContextOptions options,ITenantSetter tenantSetter) : base (options)
    {
        _tenantSetter = tenantSetter;
    }

    // =========================================================================
    // Seed GUIDs (5 Tenants: 1 Root Portal + 4 Subdomain Storefronts)
    // =========================================================================

    // Tenants
    public static readonly Guid RootTenantId = new(21, 0, 0, new byte[8]); // tenetors.com (Root Portal)
    public static readonly Guid Tenant1Id    = new(1, 0, 0, new byte[8]);  // https://tenetors.com
    public static readonly Guid Tenant2Id    = new(2, 0, 0, new byte[8]);  // https://tenetors.com
    public static readonly Guid Tenant3Id    = new(19, 0, 0, new byte[8]); // https://tenetors.com
    public static readonly Guid Tenant4Id    = new(20, 0, 0, new byte[8]); // https://tenetors.com

    // Global Identity Roles
    public static readonly Guid GlobalAdminRoleId = new(3, 0, 0, new byte[8]);
    public static readonly Guid UserRoleId        = new(4, 0, 0, new byte[8]);

    // Users
    public static readonly Guid GlobalAdminUserId  = new(5, 0, 0, new byte[8]);  // admin@system.com
    public static readonly Guid Tenant1AdminUserId = new(6, 0, 0, new byte[8]);  // tenant1.admin@test.com
    public static readonly Guid Tenant1MgrUserId   = new(7, 0, 0, new byte[8]);  // tenant1.manager@test.com
    public static readonly Guid Tenant1MemUserId   = new(8, 0, 0, new byte[8]);  // tenant1.member@test.com
    public static readonly Guid Tenant2AdminUserId = new(9, 0, 0, new byte[8]);  // tenant2.admin@test.com
    public static readonly Guid Tenant2MgrUserId   = new(10, 0, 0, new byte[8]); // tenant2.manager@test.com
    public static readonly Guid Tenant2MemUserId   = new(11, 0, 0, new byte[8]); // tenant2.member@test.com
    public static readonly Guid Tenant3AdminUserId = new(12, 0, 0, new byte[8]); // finearts@test.com
    public static readonly Guid Tenant4AdminUserId = new(13, 0, 0, new byte[8]); // lifestyles@test.com

    // Tenant Themes (5 total: 1 per tenant)
    public static readonly Guid Tenant1ThemeId    = new(17, 0, 0, new byte[8]);
    public static readonly Guid Tenant2ThemeId    = new(18, 0, 0, new byte[8]);
    public static readonly Guid RootTenantThemeId = new(22, 0, 0, new byte[8]);
    public static readonly Guid Tenant3ThemeId    = new(23, 0, 0, new byte[8]);
    public static readonly Guid Tenant4ThemeId    = new(24, 0, 0, new byte[8]);

    // =========================================================================

    public DbSet<UserRefreshToken> ApplicationUserRefreshTokens
    {
        get; set;
    }
    public DbSet<Tenant> Tenants
    {
        get; set;
    }
    public DbSet<TenantSmtpServer> TenantSmtpServers
    {
        get; set;
    }
    public DbSet<TenantUserRole> TenantUserRoles
    {
        get; set;
    }
    public DbSet<TenantTheme> TenantThemes
    {
        get; set;
    }
    public DbSet<TenantInvitation> TenantInvitations
    {
        get; set;
    }

    protected override void OnModelCreating (ModelBuilder builder)
    {
        base.OnModelCreating (builder);

        ConfigureEntitiesWithFluent (builder);
        ConfigureIndexes (builder);
        SeedData (builder);
    }

    private void ConfigureIndexes (ModelBuilder builder)
    {
    }

    private void ConfigureEntitiesWithFluent (ModelBuilder builder)
    {
        _ = builder.Entity<TenantInvitation> (static entity =>
        {
            _ = entity.Property (t => t.Email).IsRequired ();
            _ = entity.Property (t => t.Token).IsRequired ();
            _ = entity.Property (t => t.Status).IsRequired ();
            _ = entity.Property (t => t.CreatedOn).IsRequired ();
            _ = entity.Property (t => t.ExpiresOn).IsRequired ();
        });

        _ = builder.Entity<TenantInvitation> ()
            .Property (t => t.Status)
            .HasDefaultValue (InvitationStatus.Pending)
            .HasSentinel (( InvitationStatus ) ( -1 ));

        _ = builder.Entity<UserRefreshToken> (entity =>
        {
            _ = entity.HasKey (e => e.Id);
            _ = entity.Property (e => e.Id).ValueGeneratedNever ();
            _ = entity.Property (e => e.Token).IsRequired ().HasMaxLength (4000);
            _ = entity.Property (e => e.UserId).IsRequired ().HasMaxLength (450);
            _ = entity.Property (e => e.CreatedBy).HasMaxLength (256).IsRequired (false);
            _ = entity.Property (e => e.ModifiedBy).HasMaxLength (256).IsRequired (false);
            _ = entity.Property (e => e.DeletedBy).HasMaxLength (256).IsRequired (false);
            _ = entity.Property (e => e.ReplacedByToken).HasMaxLength (4000).IsRequired (false);
            _ = entity.Property (e => e.TenantContinent).HasMaxLength (100).IsRequired (false);
            _ = entity.Property (e => e.TenantCountry).HasMaxLength (100).IsRequired (false);
        });
    }

    public void SeedData (ModelBuilder builder)
    {
        // 1. Seed Root Portal + 4 Subdomain Storefronts
        RootTenantSeed (builder,RootTenantId);
        TenantSeed1 (builder,Tenant1Id);
        TenantSeed2 (builder,Tenant2Id);
        TenantSeed3 (builder,Tenant3Id);
        TenantSeed4 (builder,Tenant4Id);

        // 2. Seed Global Identity Roles
        IdentityRolesSeed (builder,GlobalAdminRoleId,UserRoleId);

        // 3. Seed Themes for all 5 Tenants
        SansSerifThemeSeed (builder,RootTenantThemeId,RootTenantId);
        SerifThemeSeed (builder,Tenant1ThemeId,Tenant1Id);
        SansSerifThemeSeed (builder,Tenant2ThemeId,Tenant2Id);
        SerifThemeSeed (builder,Tenant3ThemeId,Tenant3Id);
        SansSerifThemeSeed (builder,Tenant4ThemeId,Tenant4Id);

        // 4. Seed Global Admin (linked to Root Portal) + Tenant Users
        GlobalAdminUserSeed (builder,GlobalAdminUserId,"admin@system.com",GlobalAdminRoleId,RootTenantId);
        TenantUserSeed (builder);
    }

    private void TenantUserSeed (ModelBuilder builder)
    {
        var hasher = new PasswordHasher<ApplicationUser>();

        var testUsersConfigurationSeed = new[]
        {
            new { UserId = Tenant1AdminUserId.ToString(), RoleId = UserRoleId.ToString(), Email = "tenant1.admin@test.com",   TenantId = Tenant1Id, TenantRole = "Admin",   TenantUserRoleId = 2 },
            new { UserId = Tenant1MgrUserId.ToString(),   RoleId = UserRoleId.ToString(), Email = "tenant1.manager@test.com", TenantId = Tenant1Id, TenantRole = "Manager", TenantUserRoleId = 3 },
            new { UserId = Tenant1MemUserId.ToString(),   RoleId = UserRoleId.ToString(), Email = "tenant1.member@test.com",  TenantId = Tenant1Id, TenantRole = "Member",  TenantUserRoleId = 4 },
            new { UserId = Tenant2AdminUserId.ToString(), RoleId = UserRoleId.ToString(), Email = "tenant2.admin@test.com",   TenantId = Tenant2Id, TenantRole = "Admin",   TenantUserRoleId = 5 },
            new { UserId = Tenant2MgrUserId.ToString(),   RoleId = UserRoleId.ToString(), Email = "tenant2.manager@test.com", TenantId = Tenant2Id, TenantRole = "Manager", TenantUserRoleId = 6 },
            new { UserId = Tenant2MemUserId.ToString(),   RoleId = UserRoleId.ToString(), Email = "tenant2.member@test.com",  TenantId = Tenant2Id, TenantRole = "Member",  TenantUserRoleId = 7 },
            new { UserId = Tenant3AdminUserId.ToString(), RoleId = UserRoleId.ToString(), Email = "finearts@test.com",        TenantId = Tenant3Id, TenantRole = "Admin",   TenantUserRoleId = 8 },
            new { UserId = Tenant4AdminUserId.ToString(), RoleId = UserRoleId.ToString(), Email = "lifestyles@test.com",      TenantId = Tenant4Id, TenantRole = "Admin",   TenantUserRoleId = 9 }
        };

        foreach ( var config in testUsersConfigurationSeed )
        {
            var user = new ApplicationUser(config.UserId)
            {
                UserName = config.Email,
                NormalizedUserName = config.Email.ToUpperInvariant(),
                Email = config.Email,
                NormalizedEmail = config.Email.ToUpperInvariant(),
                EmailConfirmed = true
            };

            user.PasswordHash = hasher.HashPassword (user,"Focus@1nm");

            _ = builder.Entity<ApplicationUser> ().HasData (user);

            _ = builder.Entity<IdentityUserRole<string>> ().HasData (
                new IdentityUserRole<string>
                {
                    RoleId = config.RoleId,
                    UserId = config.UserId
                });

            _ = builder.Entity<TenantUserRole> ().HasData (
                new TenantUserRole (config.TenantUserRoleId)
                {
                    UserId = config.UserId,
                    TenantRole = config.TenantRole,
                    TenantId = config.TenantId
                });
        }

    }
    private void GlobalAdminUserSeed (ModelBuilder builder,Guid userIdGlobal,string adminGlobalEmail,Guid identityRoleId,Guid rootTenantId)
    {
        var hasher = new PasswordHasher<ApplicationUser>();

        var newAdmin = new ApplicationUser
        {
            Id = userIdGlobal.ToString(),
            UserName = adminGlobalEmail,
            NormalizedUserName = adminGlobalEmail.ToUpperInvariant(),
            Email = adminGlobalEmail,
            NormalizedEmail = adminGlobalEmail.ToUpperInvariant(),
            EmailConfirmed = true
        };

        newAdmin.PasswordHash = hasher.HashPassword (newAdmin,"Focus@1nm");

        _ = builder.Entity<ApplicationUser> ().HasData (newAdmin);

        _ = builder.Entity<IdentityUserRole<string>> ().HasData (
            new IdentityUserRole<string>
            {
                RoleId = identityRoleId.ToString (),
                UserId = userIdGlobal.ToString ()
            });

        _ = builder.Entity<TenantUserRole> ().HasData (
            new TenantUserRole (1)
            {
                UserId = userIdGlobal.ToString (),
                TenantRole = "Admin",
                TenantId = rootTenantId
            });
    }

    private void RootTenantSeed (ModelBuilder builder,Guid rootTenantId)
    {
        _ = builder.Entity<Tenant> ().HasData (new Tenant (rootTenantId)
        {
            TenantName = "Tenetors Portal",
            HostType = HostType.Domain,
            Host = "tenetors.com",
            StoreType = StoreType.FineCollections
        });
    }

    private void TenantSeed1 (ModelBuilder builder,Guid tenantId1)
    {
        _ = builder.Entity<Tenant> ().HasData (new Tenant (tenantId1)
        {
            TenantName = "Tenant 1 Collections",
            HostType = HostType.Subdomain,
            Host = "tenant1",
            StoreType = StoreType.FineCollections
        });
    }

    private void TenantSeed2 (ModelBuilder builder,Guid tenantId2)
    {
        _ = builder.Entity<Tenant> ().HasData (new Tenant (tenantId2)
        {
            TenantName = "Tenant 2 Crafts",
            HostType = HostType.Subdomain,
            Host = "tenant2",
            StoreType = StoreType.FineCrafts
        });
    }

    private void TenantSeed3 (ModelBuilder builder,Guid tenantId3)
    {
        _ = builder.Entity<Tenant> ().HasData (new Tenant (tenantId3)
        {
            TenantName = "Arts",
            HostType = HostType.Subdomain,
            Host = "finearts",
            StoreType = StoreType.FineArts
        });
    }

    private void TenantSeed4 (ModelBuilder builder,Guid tenantId4)
    {
        _ = builder.Entity<Tenant> ().HasData (new Tenant (tenantId4)
        {
            TenantName = "LifeStyles",
            HostType = HostType.Subdomain,
            Host = "lifestyles",
            StoreType = StoreType.LifeStyles
        });
    }

    private void IdentityRolesSeed (ModelBuilder builder,Guid identityRoleId1,Guid identityRoleId2)
    {
        _ = builder.Entity<IdentityRole> ().HasData (
            new IdentityRole
            {
                Id = identityRoleId1.ToString (),
                Name = "GlobalAdmin",
                NormalizedName = "GLOBALADMIN"
            },
            new IdentityRole
            {
                Id = identityRoleId2.ToString (),
                Name = "User",
                NormalizedName = "USER"
            });
    }

    private void SerifThemeSeed (ModelBuilder builder,Guid themeId,Guid tenantId)
    {
        _ = builder.Entity<TenantTheme> ().HasData (new TenantTheme
        {
            Id = themeId,
            BodyBackgroundColor = "",
            BodyColor = "",
            HeaderColor = "",
            LogoColor = "",
            ButtonBGBorderColor = "",
            MenuBackgroundColor = "",
            MenuItemHoverBGColor = "",
            MenuItemHoverColor = "",
            FontStack = "Garamond, Baskerville, 'Baskerville Old Face', 'Hoefler Text', Georgia, 'Times New Roman', serif",
            LogoRelativeFilePath = "~/favicon.ico",
            TenantId = tenantId,
            IsActive = true
        });
    }

    private void SansSerifThemeSeed (ModelBuilder builder,Guid themeId,Guid tenantId)
    {
        _ = builder.Entity<TenantTheme> ().HasData (new TenantTheme
        {
            Id = themeId,
            BodyBackgroundColor = "",
            BodyColor = "",
            HeaderColor = "",
            LogoColor = "",
            ButtonBGBorderColor = "",
            MenuBackgroundColor = "",
            MenuItemHoverBGColor = "",
            MenuItemHoverColor = "",
            FontStack = "system-ui, -apple-system, 'Segoe UI', Roboto, 'Helvetica Neue', Arial, sans-serif",
            LogoRelativeFilePath = "~/favicon.ico",
            TenantId = tenantId,
            IsActive = true
        });
    }
    private void ApplyBaseDataTenantId ()
    {
        if ( _tenantSetter == null )
        {
            return;
        }

        BaseDataModel createDataModel = _tenantSetter.CreateMetaData;
        BaseDataModel updateDataModel = _tenantSetter.UpdateMetaData;
        BaseDataModel deleteDataModel = _tenantSetter.DeleteMetaData;

        var entries = ChangeTracker.Entries()
            .Where(e =>
                e.State == EntityState.Added
                || e.State == EntityState.Modified
                || e.State == EntityState.Deleted)
            .ToArray();

        foreach ( var entry in entries )
        {
            if ( entry.Entity is INeedRootBaseEntity tenantEntity )
            {
                if ( entry.State == EntityState.Added )
                {
                    tenantEntity.CreateParameters (createDataModel);
                }
                else if ( entry.State == EntityState.Deleted )
                {
                    tenantEntity.DeleteParameters (deleteDataModel);
                }
                else if ( entry.State == EntityState.Modified )
                {
                    tenantEntity.ModifyParameters (updateDataModel);
                }
            }
        }
    }

    public override int SaveChanges ()
    {
        ApplyBaseDataTenantId ();
        return base.SaveChanges ();
    }

    public override async Task<int> SaveChangesAsync (CancellationToken cancellationToken = default)
    {
        ApplyBaseDataTenantId ();
        return await base.SaveChangesAsync (true,cancellationToken);
    }

}

