namespace Main.Infrastructure.ICrosscuttingServices;

public interface ITenantProvisioningService
{
    Task<bool> ProvisionTenantAsync (string domain,string? tenantId = null,CancellationToken cancellationToken = default);
}
