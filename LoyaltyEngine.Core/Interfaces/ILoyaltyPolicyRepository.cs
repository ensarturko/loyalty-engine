using LoyaltyEngine.Core.Entities;
using LoyaltyEngine.Core.Enums;

namespace LoyaltyEngine.Core.Interfaces;

public interface ILoyaltyPolicyRepository
{
    Task<List<LoyaltyPolicy>> GetAllAsync(PolicyType? type = null, PolicyStatus? status = null, bool? isActive = null);
    Task<LoyaltyPolicy?> GetByIdAsync(Guid id);
    Task<LoyaltyPolicy?> GetByCodeAsync(string code);
    Task<LoyaltyPolicy> CreateAsync(LoyaltyPolicy policy);
    Task<LoyaltyPolicy> UpdateAsync(LoyaltyPolicy policy);
    Task DeleteAsync(Guid id);
    Task<List<LoyaltyPolicy>> GetActivePoliciesByTypeAsync(PolicyType type);
}
