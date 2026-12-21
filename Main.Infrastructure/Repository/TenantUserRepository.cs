using Main.Infrastructure.DatabaseContext;
using Main.IRepository;
using Main.Model.Identity;
using Microsoft.EntityFrameworkCore;

namespace Main.Repository;

public class TenantUserRepository: ITenantUserRepository
{
    private readonly IdentityAppDbContext _db;

    public TenantUserRepository (IdentityAppDbContext db)
    {
        _db = db;
    }

    public async Task<bool> AddAsync (TenantUserRole membership,CancellationToken ct = default)
    {
        _ = _db.TenantUserRoles.Add (membership);
        int result = await _db.SaveChangesAsync (ct);
        return result > 0;
    }

    public async Task<bool> ExistsAsync (Guid tenantId,string userId,CancellationToken ct = default)
        => await _db.TenantUserRoles.AnyAsync (x => x.TenantId == tenantId && x.UserId == userId);

    public async Task<TenantUserRole?> GetByUserIdAsync (string userId,Guid tenantId,CancellationToken ct = default)
        => await _db.TenantUserRoles.FirstOrDefaultAsync (x => x.TenantId == tenantId && x.UserId == userId);

    public async Task<Tenant?> GetOwnedTenantByUserIdAsync (string userId,CancellationToken ct = default)
    => await _db.TenantUserRoles
        .Include (x => x.Tenant)
        .Where (x => x.UserId == userId
                 && x.TenantRole == "Admin"
                 && x.IsActive
                 && x.Tenant != null
                 && x.Tenant.IsActive)
        .OrderByDescending (x => x.TenantUserRoleId)
        .Select (x => x.Tenant)
        .FirstOrDefaultAsync (ct);
}
