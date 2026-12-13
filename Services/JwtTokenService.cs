using System.Security.Claims;
using System.Text;
using ApiUsuarios.Models;
using ApiUsuarios.Settings;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace ApiUsuarios.Services;

public class JwtTokenService
{
    // HS256 exige chave de no mínimo 256 bits (32 bytes).
    private const int MinimoBytesChave = 32;

    private readonly JwtSettings _settings;
    private readonly SigningCredentials _credenciais;

    public JwtTokenService(IOptions<JwtSettings> options)
    {
        _settings = options.Value;

        var bytesChave = Encoding.UTF8.GetBytes(_settings.Key);
        if (bytesChave.Length < MinimoBytesChave)
            throw new InvalidOperationException(
                $"A chave 'Jwt:Key' deve ter no mínimo {MinimoBytesChave} bytes para HS256.");

        _credenciais = new SigningCredentials(
            new SymmetricSecurityKey(bytesChave),
            SecurityAlgorithms.HmacSha256);
    }

    public string GerarToken(Usuario usuario)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, usuario.Id.ToString())
        };

        if (!string.IsNullOrWhiteSpace(usuario.Email))
            claims.Add(new Claim(JwtRegisteredClaimNames.Email, usuario.Email));

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _settings.Issuer,
            Audience = _settings.Audience,
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddMinutes(_settings.ExpirationMinutes),
            SigningCredentials = _credenciais
        };

        return new JsonWebTokenHandler().CreateToken(descriptor);
    }
}
