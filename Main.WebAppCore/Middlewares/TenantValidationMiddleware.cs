using Main.Infrastructure;

namespace Main.WebAppCore.Middlewares;

public class TenantValidationMiddleware
{
    private readonly RequestDelegate _next;

    public TenantValidationMiddleware (RequestDelegate next) => _next = next;

    public async Task InvokeAsync (HttpContext context)
    {
        if ( context.User.Identity?.IsAuthenticated == true && !context.User.IsInRole ("GlobalAdmin") )
        {
            var tokenTenantId = context.User.FindFirst("TenantId")?.Value;
            var tenantSetter = context.RequestServices.GetRequiredService<ITenantSetter>();

            if ( tenantSetter.ResolvedTenantId != Guid.Empty &&
                !string.Equals (tokenTenantId,tenantSetter.ResolvedTenantId.ToString (),StringComparison.OrdinalIgnoreCase) )
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsync ("Cross-tenant identity access denied.");
                return;
            }
        }

        await _next (context);
    }

}
