using ApiUsuarios.Data;
using ApiUsuarios.Models;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddOpenApi();

var app = builder.Build();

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
