using System.Text;
using System.Security.Cryptography;
using AdministracionSoluciones.Api;
using AdministracionSoluciones.Api.Repository;
using AdministracionSoluciones.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

const string reactCorsPolicy = "ReactClient";
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "SIGES API",
        Version = "v1",
        Description = "Servicios REST del Sistema de Gestión de Solicitudes."
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Ingrese el token JWT obtenido en el inicio de sesión."
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        [new OpenApiSecurityScheme
        {
            Reference = new OpenApiReference
            {
                Type = ReferenceType.SecurityScheme,
                Id = "Bearer"
            }
        }] = Array.Empty<string>()
    });
});

var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>()
    ?.Where(origin => !string.IsNullOrWhiteSpace(origin))
    .ToArray();

if (allowedOrigins is null or { Length: 0 })
{
    allowedOrigins =
    [
        "http://localhost:5173",
        "http://127.0.0.1:5173",
        "https://localhost:5173"
    ];
}

builder.Services.AddCors(options =>
{
    options.AddPolicy(reactCorsPolicy, policy =>
    {
        policy
            .WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var configuredKey = builder.Configuration["Jwt:Key"];
byte[] jwtKey;
if (string.IsNullOrWhiteSpace(configuredKey) && builder.Environment.IsDevelopment())
{
    jwtKey = RandomNumberGenerator.GetBytes(32);
}
else if (string.IsNullOrWhiteSpace(configuredKey) || Encoding.UTF8.GetByteCount(configuredKey) < 32)
{
    throw new InvalidOperationException("Configure Jwt:Key con una clave segura de al menos 32 bytes.");
}
else
{
    jwtKey = Encoding.UTF8.GetBytes(configuredKey);
}

var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "SIGES.Api";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "SIGES.React";
var signingKey = new SymmetricSecurityKey(jwtKey);
builder.Services.AddSingleton(new SesionJwt(
    jwtIssuer,
    jwtAudience,
    new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256),
    TimeSpan.FromMinutes(builder.Configuration.GetValue("Jwt:ExpirationMinutes", 60))));

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,
            ValidateAudience = true,
            ValidAudience = jwtAudience,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = signingKey,
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });

builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build());
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddSingleton<IDbConnectionFactory, DbConnectionFactory>();
builder.Services.AddScoped<UsuarioRepository>();
builder.Services.AddScoped<TareaRepository>();
builder.Services.AddScoped<CatalogoRepository>();
builder.Services.AddScoped<CatalogoService>();
builder.Services.AddScoped<BitacoraRepository>();
builder.Services.AddSingleton<ICifradoService, CifradoService>();
builder.Services.AddScoped<IBitacoraService, BitacoraService>();
builder.Services.AddScoped<ILoginService, LoginService>();
builder.Services.AddScoped<ITareaService, TareaService>();
builder.Services.AddScoped<IUsuarioService, UsuarioService>();

// SOL1/SOL2 reutilizan los servicios y repositorios Dapper de Razor Pages.
builder.Services.AddSingleton<AdministracionSoluciones.Repository.IDbConnectionFactory,
    AdministracionSoluciones.Repository.DbConnectionFactory>();
builder.Services.AddScoped<AdministracionSoluciones.Repository.ISolicitudRepository,
    AdministracionSoluciones.Repository.SolicitudRepository>();
builder.Services.AddScoped<AdministracionSoluciones.Repository.CatalogoRepository>();
builder.Services.AddScoped<AdministracionSoluciones.Repository.DesgloseRepository>();
builder.Services.AddScoped<AdministracionSoluciones.Repository.IDesgloseRepository>(sp =>
    sp.GetRequiredService<AdministracionSoluciones.Repository.DesgloseRepository>());
builder.Services.AddScoped<AdministracionSoluciones.Repository.BitacoraRepository>();
builder.Services.AddScoped<AdministracionSoluciones.Services.Abstract.IBitacoraService,
    AdministracionSoluciones.Services.BitacoraService>();
builder.Services.AddScoped<AdministracionSoluciones.Services.Abstract.ICorreoService,
    AdministracionSoluciones.Services.CorreoService>();
builder.Services.AddScoped<AdministracionSoluciones.Services.CatalogoService>();
builder.Services.AddScoped<AdministracionSoluciones.Services.Abstract.ICatalogoLookupService>(sp =>
    sp.GetRequiredService<AdministracionSoluciones.Services.CatalogoService>());
builder.Services.AddScoped<AdministracionSoluciones.Services.Abstract.ISolicitudService,
    AdministracionSoluciones.Services.SolicitudService>();
builder.Services.AddScoped<AdministracionSoluciones.Services.Abstract.IDesgloseService,
    AdministracionSoluciones.Services.DesgloseService>();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Configuration.GetValue("Swagger:Enabled", app.Environment.IsDevelopment()))
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors(reactCorsPolicy);
app.UseAuthentication();
app.UseAuthorization();

app.MapSesionEndpoints();
app.MapTareaEndpoints();
app.MapUsuarioEndpoints();
app.MapCatalogoEndpoints();

app.MapSolicitudAdministracionEndpoints();
app.MapDesgloseEndpoints();

app.Run();

public partial class Program;
