using LoyaltyEngine.Core.DTOs;
using LoyaltyEngine.Core.Enums;

namespace LoyaltyEngine.Core.Interfaces;

public interface IEngineService
{
    Task<List<LoyaltyPolicyListDto>> GetActivePoliciesAsync(PolicyType? type = null);
    Task<EvaluateEarningResponse> EvaluateEarningAsync(EvaluateRequest request);
    Task<EvaluateUsageResponse> EvaluateUsageAsync(EvaluateRequest request);
    Task<CalculateEarningResponse> CalculateEarningAsync(CalculateEarningRequest request);
    Task<CalculateUsageResponse> CalculateUsageAsync(CalculateUsageRequest request);
}
