using System.Reflection;
using Application;
using Application.Common.Contracts;
using Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi.Models;
using TemplateAPI.Security;

var builder = WebApplication.CreateBuilder(args);
var webRootPath = builder.Environment.WebRootPath ?? Path.Combine(builder.Environment.ContentRootPath, "wwwroot");

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IAuditoriaContextAccessor, HttpAuditoriaContextAccessor>();
builder.Services.AddSingleton<IAuthorizationMiddlewareResultHandler, AuditedAuthorizationMiddlewareResultHandler>();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration, webRootPath);
builder.Services.AddControllers();
builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendDevelopment", policy =>
    {
        policy
            .WithOrigins("http://localhost:5173")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath);
    }

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Ingrese el token Bearer para autenticar las solicitudes."
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});
builder.Services
    .AddAuthentication(SignedTokenAuthenticationHandler.SchemeName)
    .AddScheme<SignedTokenAuthenticationOptions, SignedTokenAuthenticationHandler>(
        SignedTokenAuthenticationHandler.SchemeName,
        options => { });
builder.Services.AddAuthorization();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseStaticFiles();

app.UseMiddleware<TemplateAPI.Middleware.ExceptionHandlingMiddleware>();

app.UseCors("FrontendDevelopment");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
