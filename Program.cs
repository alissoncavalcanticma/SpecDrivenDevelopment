using System.Text;
using ApiUsuarios.Data;
using ApiUsuarios.Models;
using ApiUsuarios.Services;
using ApiUsuarios.Settings;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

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

builder.Services.AddOpenApi();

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
        db.Usuarios.AddRange(
            new Usuario { Nome = "Ana Silva", Email = "ana.silva@email.com", Senha = "senha123" },
            new Usuario { Nome = "Bruno Costa", Email = "bruno.costa@email.com", Senha = "senha456" },
            new Usuario { Nome = "Carla Souza", Email = null, Senha = "senha789" }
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
    .WithTags("Usuarios");

// GET /usuarios/{id}
app.MapGet("/usuarios/{id}", async (int id, AppDbContext db) =>
    await db.Usuarios.FindAsync(id) is Usuario usuario
        ? Results.Ok(usuario)
        : Results.NotFound())
    .WithName("GetUsuarioById")
    .WithTags("Usuarios");

// POST /usuarios
app.MapPost("/usuarios", async (Usuario usuario, AppDbContext db) =>
{
    if (string.IsNullOrWhiteSpace(usuario.Nome))
        return Results.BadRequest("O campo Nome é obrigatório.");

    if (string.IsNullOrWhiteSpace(usuario.Senha))
        return Results.BadRequest("O campo Senha é obrigatório.");

    db.Usuarios.Add(usuario);
    await db.SaveChangesAsync();
    return Results.Created($"/usuarios/{usuario.Id}", usuario);
})
.WithName("CreateUsuario")
.WithTags("Usuarios");

// PUT /usuarios/{id}
app.MapPut("/usuarios/{id}", async (int id, Usuario input, AppDbContext db) =>
{
    if (string.IsNullOrWhiteSpace(input.Nome))
        return Results.BadRequest("O campo Nome é obrigatório.");

    if (string.IsNullOrWhiteSpace(input.Senha))
        return Results.BadRequest("O campo Senha é obrigatório.");

    var usuario = await db.Usuarios.FindAsync(id);
    if (usuario is null) return Results.NotFound();

    usuario.Nome = input.Nome;
    usuario.Email = input.Email;
    usuario.Senha = input.Senha;

    await db.SaveChangesAsync();
    return Results.Ok(usuario);
})
.WithName("UpdateUsuario")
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
.WithTags("Usuarios");

app.Run();
