using Microsoft.AspNetCore.Antiforgery;
using Microsoft.Extensions.Options;

namespace Main.WebAppCore.Middlewares;

public class TenantAntiforgeryOptionMiddleware: IConfigureOptions<AntiforgeryOptions>
{
    public void Configure (AntiforgeryOptions options)
    {
        options.Cookie.Name = ".AspNetCore.Antiforgery";
        options.Cookie.Path = "/";
        options.Cookie.HttpOnly = true;
        options.HeaderName = "X-XSRF-TOKEN";
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Lax;
    }
}
