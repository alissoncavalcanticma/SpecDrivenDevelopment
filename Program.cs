using System.Text;
using ApiUsuarios.Data;
using ApiUsuarios.DTOs;
using ApiUsuarios.Models;
using ApiUsuarios.Services;
using ApiUsuarios.Settings;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// JWT Bearer
var jwtIssuer = builder.Configuration["Jwt:Issuer"];
var jwtAudience = builder.Configuration["Jwt:Audience"];
var jwtKey = builder.Configuration["Jwt:Key"];

if (string.IsNullOrWhiteSpace(jwtKey))
    throw new InvalidOperationException(
        "A configuração 'Jwt:Key' é obrigatória. Defina-a via user-secrets, variável de ambiente 'Jwt__Key' ou appsettings.Development.json.");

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
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();

builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection(JwtSettings.SectionName));
builder.Services.AddSingleton<JwtTokenService>();
builder.Services.AddSingleton<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();
builder.Services.AddScoped<AuthService>();

const string EsquemaBearer = "Bearer";

builder.Services.AddOpenApi(options =>
{
    // Declara o esquema Bearer (JWT) no documento, habilitando o botão Authorize do Swagger UI.
    options.AddDocumentTransformer((document, context, ct) =>
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes[EsquemaBearer] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "Informe o token obtido em POST /api/auth/login."
        };

        // Aplica o requisito somente às operações cujo endpoint exige autorização e não é anônimo.
        var requisito = new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference(EsquemaBearer, document)] = new List<string>()
        };

        foreach (var descricao in context.DescriptionGroups.SelectMany(g => g.Items))
        {
            var metadata = descricao.ActionDescriptor.EndpointMetadata;
            var protegida = metadata.OfType<IAuthorizeData>().Any() && !metadata.OfType<IAllowAnonymous>().Any();
            if (!protegida) continue;

            var caminho = "/" + descricao.RelativePath;
            if (document.Paths is null || !document.Paths.TryGetValue(caminho, out var itemCaminho)) continue;
            if (descricao.HttpMethod is null) continue;
            var metodo = new HttpMethod(descricao.HttpMethod);
            if (itemCaminho.Operations is null || !itemCaminho.Operations.TryGetValue(metodo, out var operacao)) continue;

            operacao.Security ??= new List<OpenApiSecurityRequirement>();
            operacao.Security.Add(requisito);
        }

        return Task.CompletedTask;
    });
});

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();

    if (!db.Usuarios.Any())
    {
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<Usuario>>();

        static Usuario CriarSeed(IPasswordHasher<Usuario> hasher, string nome, string? email, string senha)
        {
            var usuario = new Usuario { Nome = nome, Email = email };
            usuario.Senha = hasher.HashPassword(usuario, senha);
            return usuario;
        }

        db.Usuarios.AddRange(
            CriarSeed(hasher, "Ana Silva", "ana.silva@email.com", "senha123"),
            CriarSeed(hasher, "Bruno Costa", "bruno.costa@email.com", "senha456"),
            CriarSeed(hasher, "Carla Souza", null, "senha789")
        );
        db.SaveChanges();
    }

    app.MapOpenApi();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/openapi/v1.json", "ApiUsuarios v1"));
}

// GET /usuarios
app.MapGet("/usuarios", async (AppDbContext db) =>
    await db.Usuarios.ToListAsync())
    .WithName("GetUsuarios")
    .RequireAuthorization()
    .WithTags("Usuarios");

// GET /usuarios/{id}
app.MapGet("/usuarios/{id}", async (int id, AppDbContext db) =>
    await db.Usuarios.FindAsync(id) is Usuario usuario
        ? Results.Ok(usuario)
        : Results.NotFound())
    .WithName("GetUsuarioById")
    .RequireAuthorization()
    .WithTags("Usuarios");

// POST /usuarios
app.MapPost("/usuarios", async (Usuario usuario, AppDbContext db, IPasswordHasher<Usuario> hasher) =>
{
    if (string.IsNullOrWhiteSpace(usuario.Nome))
        return Results.BadRequest("O campo Nome é obrigatório.");

    if (string.IsNullOrWhiteSpace(usuario.Senha))
        return Results.BadRequest("O campo Senha é obrigatório.");

    usuario.Senha = hasher.HashPassword(usuario, usuario.Senha);
    db.Usuarios.Add(usuario);
    await db.SaveChangesAsync();
    return Results.Created($"/usuarios/{usuario.Id}", usuario);
})
.WithName("CreateUsuario")
.RequireAuthorization()
.WithTags("Usuarios");

// PUT /usuarios/{id}
app.MapPut("/usuarios/{id}", async (int id, Usuario input, AppDbContext db, IPasswordHasher<Usuario> hasher) =>
{
    if (string.IsNullOrWhiteSpace(input.Nome))
        return Results.BadRequest("O campo Nome é obrigatório.");

    if (string.IsNullOrWhiteSpace(input.Senha))
        return Results.BadRequest("O campo Senha é obrigatório.");

    var usuario = await db.Usuarios.FindAsync(id);
    if (usuario is null) return Results.NotFound();

    usuario.Nome = input.Nome;
    usuario.Email = input.Email;
    usuario.Senha = hasher.HashPassword(usuario, input.Senha);

    await db.SaveChangesAsync();
    return Results.Ok(usuario);
})
.WithName("UpdateUsuario")
.RequireAuthorization()
.WithTags("Usuarios");

// DELETE /usuarios/{id}
app.MapDelete("/usuarios/{id}", async (int id, AppDbContext db) =>
{
    var usuario = await db.Usuarios.FindAsync(id);
    if (usuario is null) return Results.NotFound();

    db.Usuarios.Remove(usuario);
    await db.SaveChangesAsync();
    return Results.NoContent();
})
.WithName("DeleteUsuario")
.RequireAuthorization()
.WithTags("Usuarios");

// POST /api/auth/login
app.MapPost("/api/auth/login", async (LoginRequestDTO request, AuthService authService, CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(request.Email))
        return Results.BadRequest("O campo Email é obrigatório.");

    if (string.IsNullOrWhiteSpace(request.Senha))
        return Results.BadRequest("O campo Senha é obrigatório.");

    var resposta = await authService.LoginAsync(request, ct);
    return resposta is null ? Results.Unauthorized() : Results.Ok(resposta);
})
.WithName("Login")
.WithTags("Auth")
.AllowAnonymous();

app.Run();
