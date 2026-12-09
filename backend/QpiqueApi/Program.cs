using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using QpiqueApi.Controllers;
using QpiqueApi.Data;
using QpiqueApi.DTOs;
using QpiqueApi.Models;
using QpiqueApi.Swagger;

var builder = WebApplication.CreateBuilder(args);

var connection = builder.Configuration.GetConnectionString("PostgreSQL")
    ?? throw new InvalidOperationException("Connection string PostgreSQL no encontrada.");

builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseNpgsql(connection));

builder.Services
    .AddIdentity<Usuario, IdentityRole>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.User.RequireUniqueEmail = true;
    })
    .AddRoles<IdentityRole>()
    .AddErrorDescriber<SpanishIdentityErrorDescriber>()
    .AddEntityFrameworkStores<ApplicationDbContext>();

var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("Jwt:Key no configurada.");

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ClockSkew = TimeSpan.Zero
        };
    });

// Origen del frontend web y, si se usa WebView/Capacitor en Android, el origen del emulador.
// Las apps nativas de Kotlin no envían Origin, por lo que CORS no las afecta.
var frontendOrigins = builder.Configuration.GetSection("Frontend:Origins").Get<string[]>()
    ?? (builder.Configuration["Frontend:Origin"] ?? "http://localhost:5173")
        .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

builder.Services.AddCors(options =>
    options.AddPolicy("Frontend", policy => policy
        .WithOrigins(frontendOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials()));

builder.Services.AddScoped<JwtTokenService>();
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        // Contrato estable para navegadores y clientes Kotlin (camelCase en JSON).
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.Never;
    });

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
});

var swaggerEnabled = builder.Configuration.GetValue("Swagger:Enabled", true);

if (swaggerEnabled)
{
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(options =>
    {
        options.SwaggerDoc("v1", new OpenApiInfo
        {
            Title = "Qpique API",
            Version = "v1",
            Description = "API REST de Qpique. Autenticación con JWT: obtené el token en " +
                          "POST /api/auth/login y usalo como `Authorization: Bearer <token>`. " +
                          "Todas las respuestas son JSON en camelCase y las imágenes se devuelven como rutas relativas.",
            Contact = new OpenApiContact { Name = "Qpique" }
        });

        options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "Token JWT devuelto por POST /api/auth/login. Pegalo sin la palabra 'Bearer'; Swagger la agrega."
        });

        // El requisito Bearer se aplica por operación, para que login/register y los
        // endpoints públicos no aparezcan con candado en Swagger.
        options.OperationFilter<JwtSecurityOperationFilter>();

        var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
        var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
        if (File.Exists(xmlPath))
            options.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);
    });
}

var app = builder.Build();

// Preparación inicial de la base de datos.
using (var scope = app.Services.CreateScope())
{
    // En un contenedor la base arranca vacía: aplicar migraciones automáticamente.
    if (builder.Configuration.GetValue("Database:AutoMigrate", false))
    {
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await db.Database.MigrateAsync();
    }

    // Roles iniciales del sistema.
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    foreach (var role in new[] { "Administrador", "Empleado" })
    {
        if (!await roleManager.RoleExistsAsync(role))
            await roleManager.CreateAsync(new IdentityRole(role));
    }

    // Usuario administrador inicial opcional (se crea solo si no existe).
    var adminEmail = builder.Configuration["AdminSeed:Email"];
    var adminPassword = builder.Configuration["AdminSeed:Password"];
    if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword))
    {
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<Usuario>>();
        var admin = await userManager.FindByEmailAsync(adminEmail);

        if (admin == null)
        {
            admin = new Usuario
            {
                Nombre = builder.Configuration["AdminSeed:Nombre"] ?? "Admin",
                Apellido = builder.Configuration["AdminSeed:Apellido"] ?? "Qpique",
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true,
                Avatar = "/img/avatar.png"
            };

            var result = await userManager.CreateAsync(admin, adminPassword);
            if (!result.Succeeded)
                throw new InvalidOperationException(
                    "No se pudo crear el administrador inicial: " +
                    string.Join(". ", result.Errors.Select(e => e.Description)));
        }

        if (!await userManager.IsInRoleAsync(admin, "Administrador"))
            await userManager.AddToRoleAsync(admin, "Administrador");
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    // Respuesta JSON uniforme también para excepciones no controladas.
    app.UseExceptionHandler(errorApp => errorApp.Run(async context =>
    {
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(new ErrorDto
        {
            Message = "Ocurrió un error inesperado. Intente nuevamente más tarde."
        });
    }));
    app.UseHsts();
}

if (swaggerEnabled)
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Qpique API v1");
        options.RoutePrefix = "swagger";
        options.DocumentTitle = "Qpique API - Swagger";
    });
    app.MapGet("/", () => Results.Redirect("/swagger"))
        .ExcludeFromDescription();
}

app.UseStaticFiles();
app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.MapGet("/health", () => Results.Ok(new HealthDto { Status = "ok" }))
    .AllowAnonymous()
    .WithName("Health")
    .WithTags("System")
    .Produces<HealthDto>(StatusCodes.Status200OK);

app.Run();
