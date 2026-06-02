using LoyaltyEngine.Core.Entities;
using LoyaltyEngine.Core.Enums;
using LoyaltyEngine.Core.Interfaces;
using LoyaltyEngine.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace LoyaltyEngine.Infrastructure.Repositories;

public class LoyaltyPolicyRepository : ILoyaltyPolicyRepository
{
    private readonly AppDbContext _db;

    public LoyaltyPolicyRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<LoyaltyPolicy>> GetAllAsync(PolicyType? type = null, PolicyStatus? status = null, bool? isActive = null)
    {
        var query = _db.LoyaltyPolicies
            .Include(x => x.Actions)
            .AsQueryable();

        if (type.HasValue) query = query.Where(x => x.PolicyType == type.Value);
        if (status.HasValue) query = query.Where(x => x.Status == status.Value);
        if (isActive.HasValue) query = query.Where(x => x.IsActive == isActive.Value);

        return await query.OrderByDescending(x => x.CreatedAt).ToListAsync();
    }

    public async Task<LoyaltyPolicy?> GetByIdAsync(Guid id)
    {
        return await _db.LoyaltyPolicies
            .Include(x => x.Conditions)
            .Include(x => x.Actions)
            .Include(x => x.Approvals)
            .FirstOrDefaultAsync(x => x.Id == id);
    }

    public async Task<LoyaltyPolicy?> GetByCodeAsync(string code)
    {
        return await _db.LoyaltyPolicies.FirstOrDefaultAsync(x => x.Code == code);
    }

    public async Task<LoyaltyPolicy> CreateAsync(LoyaltyPolicy policy)
    {
        policy.Id = Guid.NewGuid();
        policy.CreatedAt = DateTime.UtcNow;
        policy.UpdatedAt = DateTime.UtcNow;
        _db.LoyaltyPolicies.Add(policy);
        await _db.SaveChangesAsync();
        return policy;
    }

    public async Task<LoyaltyPolicy> UpdateAsync(LoyaltyPolicy policy)
    {
        policy.UpdatedAt = DateTime.UtcNow;
        _db.LoyaltyPolicies.Update(policy);
        await _db.SaveChangesAsync();
        return policy;
    }

    public async Task DeleteAsync(Guid id)
    {
        var policy = await _db.LoyaltyPolicies.FindAsync(id);
        if (policy != null)
        {
            _db.LoyaltyPolicies.Remove(policy);
            await _db.SaveChangesAsync();
        }
    }

    public async Task<List<LoyaltyPolicy>> GetActivePoliciesByTypeAsync(PolicyType type)
    {
        var now = DateTime.UtcNow;
        return await _db.LoyaltyPolicies
            .Include(x => x.Conditions)
            .Include(x => x.Actions)
            .Where(x =>
                x.PolicyType == type &&
                x.IsActive &&
                x.Status == PolicyStatus.Approved &&
                (x.StartDate == null || x.StartDate <= now) &&
                (x.EndDate == null || x.EndDate >= now))
            .OrderBy(x => x.Priority)
            .ToListAsync();
    }
}
