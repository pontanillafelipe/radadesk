namespace Radadesk.Api.Models;

public class Usuario
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public Rol Rol { get; set; } =Rol.Usuario;
    public DateTime FechaCreacion { get; set; } = DateTime.Now;
}