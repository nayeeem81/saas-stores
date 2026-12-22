using Main.Infrastructure;
using Microsoft.AspNetCore.Antiforgery;

namespace Main.WebAppCore.Middlewares;

public class TenantAntiforgeryDataProvider: IAntiforgeryAdditionalDataProvider
{
    public string GetAdditionalData (HttpContext context)
    {
        var tenantSetter = context.RequestServices.GetService<ITenantSetter>();
        return ( tenantSetter?.ResolvedTenantId ?? Guid.Empty ).ToString ();
    }

    public bool ValidateAdditionalData (HttpContext context,string additionalData)
    {
        var tenantSetter = context.RequestServices.GetService<ITenantSetter>();
        var currentTenantId = (tenantSetter?.ResolvedTenantId ?? Guid.Empty).ToString();
        return string.Equals (currentTenantId,additionalData,StringComparison.OrdinalIgnoreCase);
    }
}
