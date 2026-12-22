using Main.Common.Models;
using Main.Services;
using Microsoft.Extensions.Caching.Memory;

namespace Main.WebAppCore.DependentServices;

public static class TenantResolutionExtensions
{
    public static async Task<TenantDataModel?> TryResolveTenantAsync (
        this HttpContext context,
        ITenancyService tenancyService,
        IMemoryCache memoryCache)
    {
        var config = context.RequestServices.GetRequiredService<IConfiguration>();
        var configuredRoot = config.GetValue<string>("Tenancy:RootDomain");
        var rootDomain = string.IsNullOrWhiteSpace(configuredRoot)
            ? "tenetors.com"
            : configuredRoot.Trim().ToLowerInvariant();

        string host = context.Request.Host.Host.Trim().ToLowerInvariant();
        if ( host.StartsWith ("www.") )
        {
            host = host.Substring (4);
        }

        string lookupHost;

        if ( host == rootDomain )
        {
            // 1. Root Portal (tenetors.com -> matches Host = "tenetors.com")
            lookupHost = rootDomain;
        }
        else if ( host.EndsWith ($".{rootDomain}") )
        {
            // 2. Subdomain Storefront (e.g., https://tenetors.com -> matches Host = "tenant1")
            lookupHost = host.Substring (0,host.Length - rootDomain.Length - 1);
        }
        else
        {
            // 3. Custom Domain Storefront (e.g., myshop.com -> matches CustomDomain = "myshop.com")
            lookupHost = host;
        }

        if ( !string.IsNullOrEmpty (lookupHost) )
        {
            TenantDataModel? tenantDataModel =
                await memoryCache.GetOrCreateAsync($"tenant_{lookupHost}", async entry =>
                {
                    _ = entry.SetSize(1);
                    _ = entry.SetSlidingExpiration(TimeSpan.FromHours(1));
                    _ = entry.SetAbsoluteExpiration(TimeSpan.FromHours(1));

                    return await tenancyService.FindHostAsync(lookupHost);
                });

            if ( tenantDataModel != null )
            {
                return tenantDataModel;
            }
        }

        return null;
    }
}
