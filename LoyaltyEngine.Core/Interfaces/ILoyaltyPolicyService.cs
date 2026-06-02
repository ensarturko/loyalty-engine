using LoyaltyEngine.Core.DTOs;
using LoyaltyEngine.Core.Enums;

namespace LoyaltyEngine.Core.Interfaces;

public interface ILoyaltyPolicyService
{
    Task<List<LoyaltyPolicyListDto>> GetPoliciesAsync(PolicyType? type = null, PolicyStatus? status = null, bool? isActive = null);
    Task<LoyaltyPolicyDetailDto> GetPolicyAsync(Guid id);
    Task<LoyaltyPolicyDetailDto> CreatePolicyAsync(CreateLoyaltyPolicyRequest request, string userId);
    Task<LoyaltyPolicyDetailDto> UpdatePolicyAsync(Guid id, UpdateLoyaltyPolicyRequest request, string userId);
    Task DeletePolicyAsync(Guid id);
    Task SubmitForApprovalAsync(Guid id, string userId);
    Task ApproveAsync(Guid id, string userId, string notes);
    Task RejectAsync(Guid id, string userId, string notes);
}
