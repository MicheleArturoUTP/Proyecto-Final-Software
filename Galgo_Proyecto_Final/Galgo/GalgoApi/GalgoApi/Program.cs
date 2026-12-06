using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;
using GalgoApi.Datos;
using GalgoApi.Servicios;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// REGISTRO DE SERVICIOS

builder.Services.AddControllers();

// Swagger con botón "Authorize" para probar los endpoints con el token JWT.
builder.Services.AddOpenApi(options =>
    options.AddDocumentTransformer((documento, contexto, cancelacion) =>
    {
        documento.Components ??= new OpenApiComponents();
        documento.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        documento.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "Pegue el token que devuelve POST /api/auth/login (sin la palabra Bearer)."
        };

        documento.Security ??= new List<OpenApiSecurityRequirement>();
        documento.Security.Add(new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", documento)] = new List<string>()
        });

        return Task.CompletedTask;
    }));

// Respuestas de error con formato estándar (ProblemDetails).
builder.Services.AddProblemDetails();

// El DbContext generado, con la cadena de conexión de appsettings.json.
builder.Services.AddDbContext<ContextoGalgo>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("GalgoDb")));

// Autenticación con token JWT (la clave está en la sección Jwt de la configuración).
string claveJwt = builder.Configuration["Jwt:Clave"] ?? string.Empty;
if (claveJwt.Length < 32)
{
    // Si falta la clave o es muy corta, la API no arranca.
    throw new InvalidOperationException(
        "Falta la clave del token JWT o tiene menos de 32 caracteres. " +
        "Defínala con: dotnet user-secrets set \"Jwt:Clave\" \"una-clave-larga-y-secreta-de-32-o-mas-caracteres\"");
}

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Emisor"],
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audiencia"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(claveJwt)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1)
        };

        // En cada solicitud se comprueba que la cuenta siga existiendo y tenga el mismo rol.
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async contexto =>
            {
                string? idToken = contexto.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                string? rolToken = contexto.Principal?.FindFirstValue(ClaimTypes.Role);
                var bd = contexto.HttpContext.RequestServices.GetRequiredService<ContextoGalgo>();

                bool vigente = int.TryParse(idToken, out int usuarioId)
                    && await bd.Usuarios.AsNoTracking().AnyAsync(u => u.Id == usuarioId && u.Rol == rolToken);

                if (!vigente)
                {
                    contexto.Fail("La cuenta ya no existe o cambió de rol.");
                }
            }
        };
    });
builder.Services.AddAuthorization();

builder.Services.AddScoped<IServicioToken, ServicioToken>();
builder.Services.AddScoped<IServicioCorreo, ServicioCorreo>();
builder.Services.AddScoped<IServicioAutenticacion, ServicioAutenticacion>();
builder.Services.AddScoped<IServicioPerfil, ServicioPerfil>();
builder.Services.AddScoped<IServicioClientes, ServicioClientes>();
builder.Services.AddScoped<IServicioUsuarios, ServicioUsuarios>();
builder.Services.AddScoped<IServicioAbonos, ServicioAbonos>();
builder.Services.AddScoped<IServicioCitas, ServicioCitas>();
builder.Services.AddScoped<IServicioFacturas, ServicioFacturas>();
builder.Services.AddScoped<IServicioReportes, ServicioReportes>();

// Páginas que pueden llamar a la API (sección Cors:Origenes; por defecto Live Server).
string[] origenesPermitidos = builder.Configuration.GetSection("Cors:Origenes").Get<string[]>()
    ?? new[] { "http://localhost:5500", "http://127.0.0.1:5500" };

builder.Services.AddCors(options =>
{
    options.AddPolicy("PermitirFrontend", policy =>
        policy.WithOrigins(origenesPermitidos)
              .AllowAnyHeader()
              .AllowAnyMethod());
});

// Límite de intentos por IP para inicio de sesión y registro.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("auth", contexto =>
        RateLimitPartition.GetFixedWindowLimiter(
            contexto.Connection.RemoteIpAddress?.ToString() ?? "desconocida",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 20,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
});

var app = builder.Build();

// ADMINISTRADOR INICIAL: se crea si todavía no existe ninguno.
using (var alcance = app.Services.CreateScope())
{
    await alcance.ServiceProvider.GetRequiredService<IServicioAutenticacion>().AsegurarAdministradorAsync();
}

// PIPELINE HTTP

// Responde 500 ante cualquier error no controlado, sin mostrar detalles internos.
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
        options.SwaggerEndpoint("/openapi/v1.json", "API Galgo v1"));
}

app.UseHttpsRedirection();

// El orden importa: CORS, luego autenticación y luego autorización.
app.UseCors("PermitirFrontend");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
