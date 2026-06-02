using LoyaltyEngine.Core.Interfaces;
using LoyaltyEngine.Infrastructure.Data;
using LoyaltyEngine.Infrastructure.Repositories;
using LoyaltyEngine.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LoyaltyEngine.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(config.GetConnectionString("DefaultConnection")));

        services.AddScoped<ILoyaltyPolicyRepository, LoyaltyPolicyRepository>();
        services.AddScoped<ILoyaltyPolicyService, LoyaltyPolicyService>();
        services.AddScoped<IEngineService, EngineService>();

        return services;
    }
}
