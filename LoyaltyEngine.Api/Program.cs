using System.Reflection;
using LoyaltyEngine.Infrastructure;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("backoffice", new OpenApiInfo
    {
        Title = "Loyalty Engine — Backoffice API",
        Version = "v1",
        Description = "LoyaltyPolicy CRUD, approval workflow endpoints"
    });

    c.SwaggerDoc("engine", new OpenApiInfo
    {
        Title = "Loyalty Engine — Engine API",
        Version = "v1",
        Description = "Policy evaluation endpoints for cart earning & redemption"
    });

    c.AddSecurityDefinition("X-User-Id", new OpenApiSecurityScheme
    {
        In = ParameterLocation.Header,
        Name = "X-User-Id",
        Type = SecuritySchemeType.ApiKey,
        Description = "Kullanıcı kimliği. Backoffice işlemlerinde (submit, approve, reject) zorunludur. Örnek: `backoffice-user`, `manager-1`"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "X-User-Id" }
            },
            Array.Empty<string>()
        }
    });

    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath)) c.IncludeXmlComments(xmlPath);

    c.DocInclusionPredicate((docName, apiDesc) =>
    {
        var tags = apiDesc.ActionDescriptor.EndpointMetadata
            .OfType<Microsoft.AspNetCore.Mvc.ApiExplorerSettingsAttribute>()
            .Select(a => a.GroupName)
            .Where(g => g != null)
            .ToList();

        apiDesc.ActionDescriptor.RouteValues.TryGetValue("controller", out var controllerName);
        controllerName ??= "";

        return docName switch
        {
            "backoffice" => controllerName == "LoyaltyPolicies",
            "engine" => controllerName == "Engine",
            _ => false
        };
    });
});

builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.WithOrigins("http://localhost:5173", "http://localhost:3000")
              .AllowAnyHeader()
              .AllowAnyMethod());
});

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/backoffice/swagger.json", "Backoffice API");
    c.SwaggerEndpoint("/swagger/engine/swagger.json", "Engine API");
    c.RoutePrefix = string.Empty;
});

app.UseCors();
app.MapControllers();

app.Run();
