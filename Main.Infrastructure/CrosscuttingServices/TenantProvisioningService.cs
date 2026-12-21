using Main.Infrastructure.ICrosscuttingServices;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Net.Http.Json;

namespace Main.Infrastructure.CrosscuttingServices;

public class TenantProvisioningService: ITenantProvisioningService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<TenantProvisioningService> _logger;

    public TenantProvisioningService (
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<TenantProvisioningService> logger)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<bool> ProvisionTenantAsync (string domain,string? tenantId = null,CancellationToken cancellationToken = default)
    {
        if ( string.IsNullOrWhiteSpace (domain) )
        {
            return false;
        }

        var configuredDomain = _configuration.GetValue<string>("Tenancy:RootDomain");
        var baseDomain = string.IsNullOrWhiteSpace(configuredDomain) ? "local" : configuredDomain.Trim();
        var provisionerBaseUrl = _configuration["Provisioner:BaseUrl"];
        var provisionerApiKey = _configuration["Provisioner:ApiKey"];

        if ( !Uri.TryCreate (provisionerBaseUrl,UriKind.Absolute,out var provisionerUri)
            || string.IsNullOrWhiteSpace (provisionerApiKey) )
        {
            _logger.LogWarning ("Provisioner:BaseUrl or Provisioner:ApiKey is missing; skipping SSL provisioning.");
            return false;
        }

        var fullDomain = domain.Contains('.')
            ? domain.Trim().ToLowerInvariant()
            : $"{domain.Trim().ToLowerInvariant()}.{baseDomain}";

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(provisionerUri, "provision-tenant"))
            {
                Content = JsonContent.Create(new
                {
                    domain = fullDomain,
                    tenant_id = tenantId
                })
            };
            request.Headers.Add ("X-Internal-Api-Key",provisionerApiKey);

            using var response = await _httpClient.SendAsync(request, cancellationToken);
            if ( response.IsSuccessStatusCode )
            {
                _logger.LogInformation ("Provisioned SSL & Nginx config for {Domain}",fullDomain);
                return true;
            }

            var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogWarning ("Python provisioner returned HTTP {StatusCode} for {Domain}: {Error}",
                response.StatusCode,fullDomain,errorBody);
            return false;
        }
        catch ( Exception ex )
        {
            _logger.LogError (ex,"Could not reach python-provisioner for {Domain}",fullDomain);
            return false;
        }
    }
}
