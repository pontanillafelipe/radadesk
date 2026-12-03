using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Radadesk.Api.Data;
using Radadesk.Api.DTOs;
using Radadesk.Api.Models;

namespace Radadesk.Api.Services;

public interface IAuthService
{
    Task<AuthResponseDto?> RegisterAsync(RegisterDto dto);
    Task<AuthResponseDto?> LoginAsync(LoginDto dto);
}

public class AuthService : IAuthService
{
    private readonly RadadeskDbContext _db;
    private readonly IConfiguration _config;

    public AuthService(RadadeskDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    // Devuelve null si el email ya está registrado
    public async Task<AuthResponseDto?> RegisterAsync(RegisterDto dto)
    {
        var email = dto.Email.Trim().ToLowerInvariant();

        if (await _db.Usuarios.AnyAsync(u => u.Email == email))
            return null;

        var usuario = new Usuario
        {
            Nombre = dto.Nombre.Trim(),
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
            Rol = Rol.Usuario
        };

        _db.Usuarios.Add(usuario);
        await _db.SaveChangesAsync();

        return GenerarRespuesta(usuario);
    }

    // Devuelve null si las credenciales son inválidas
    public async Task<AuthResponseDto?> LoginAsync(LoginDto dto)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        var usuario = await _db.Usuarios.FirstOrDefaultAsync(u => u.Email == email);

        if (usuario is null || !BCrypt.Net.BCrypt.Verify(dto.Password, usuario.PasswordHash))
            return null;

        return GenerarRespuesta(usuario);
    }

    private AuthResponseDto GenerarRespuesta(Usuario usuario)
    {
        var key = _config["Jwt:Key"]
            ?? throw new InvalidOperationException("Falta la configuración Jwt:Key");

        var expira = DateTime.UtcNow.AddHours(2);

        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
                new Claim(ClaimTypes.Email, usuario.Email),
                new Claim(ClaimTypes.Role, usuario.Rol.ToString())
            }),
            Expires = expira,
            Issuer = _config["Jwt:Issuer"],
            Audience = _config["Jwt:Audience"],
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
                SecurityAlgorithms.HmacSha256)
        };

        var token = new JsonWebTokenHandler().CreateToken(descriptor);

        return new AuthResponseDto
        {
            Token = token,
            Expira = expira,
            Nombre = usuario.Nombre,
            Email = usuario.Email,
            Rol = usuario.Rol.ToString()
        };
    }
}