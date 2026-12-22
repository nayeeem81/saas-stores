using Main.Common.Models;
using Main.Infrastructure;
using Main.Services;
using Main.WebAppCore.DependentServices;
using Microsoft.Extensions.Caching.Memory;

namespace Main.WebAppCore.Middlewares;

public class TenantResolverMiddleware
{
    private readonly RequestDelegate _next;

    public TenantResolverMiddleware (RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync (
        HttpContext context,
        ITenantSetter tenantSetter,
        ITenancyService tenancyService,
        IThemeService themeService,
        IMemoryCache memoryCache,
        ILogger<TenantResolverMiddleware> logger)
    {
        TenantDataModel? resolvedTenant =
            await TenantResolutionExtensions.TryResolveTenantAsync(
                context, tenancyService, memoryCache);

        if ( resolvedTenant != null )
        {
            tenantSetter.ResolvedTenantId = resolvedTenant.ResolvedTenantId;
            tenantSetter.CurrentTenant = resolvedTenant;
            tenantSetter.CurrentTenant.ResolvedTenantId = resolvedTenant.ResolvedTenantId;
            tenantSetter.CurrentTenant.StoreType = resolvedTenant.StoreType;
            context.Items["TenantId"] = resolvedTenant.ResolvedTenantId;

            TenantThemeModel? tenantTheme =
                await memoryCache.GetOrCreateAsync($"tenanttheme_{resolvedTenant.ResolvedTenantId}", async entry =>
                {
                    _ = entry.SetSize(1);
                    _ = entry.SetSlidingExpiration(TimeSpan.FromMinutes(10));
                    _ = entry.SetAbsoluteExpiration(TimeSpan.FromHours(1));

                    return await themeService.GetThemeByTenantAsync(resolvedTenant.ResolvedTenantId);
                });

            if ( tenantTheme == null )
            {
                tenantSetter.CurrentTenant.TenantThemeModel = new TenantThemeModel ()
                {
                    Default = true,
                    FontStack = "system-ui, -apple-system, 'Segoe UI', Roboto, 'Helvetica Neue', Arial, sans-serif",
                    LogoRelativeFilePath = "~/favicon.ico"
                };
            }
            else
            {
                tenantSetter.CurrentTenant.TenantThemeModel = tenantTheme;
            }
        }

        await _next (context);
    }
}
