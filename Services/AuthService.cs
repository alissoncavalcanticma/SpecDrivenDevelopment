using ApiUsuarios.Data;
using ApiUsuarios.DTOs;
using ApiUsuarios.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;

namespace ApiUsuarios.Services;

public class AuthService(
    AppDbContext db,
    IPasswordHasher<Usuario> passwordHasher,
    JwtTokenService jwtTokenService)
{
    // Retorna null quando as credenciais são inválidas.
    public async Task<LoginResponseDTO?> LoginAsync(LoginRequestDTO request, CancellationToken ct = default)
    {
        var usuario = await db.Usuarios.FirstOrDefaultAsync(u => u.Email == request.Email, ct);
        if (usuario is null) return null;

        var resultado = passwordHasher.VerifyHashedPassword(usuario, usuario.Senha, request.Senha!);
        if (resultado == PasswordVerificationResult.Failed) return null;

        var token = jwtTokenService.GerarToken(usuario);
        var expiraEm = new JsonWebTokenHandler().ReadJsonWebToken(token).ValidTo;

        return new LoginResponseDTO(token, "Bearer", expiraEm);
    }
}
