namespace Radadesk.Api.Models;

public class Ticket
{
    public int Id { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public Prioridad Prioridad { get; set; } = Prioridad.Media;
    public EstadoTicket Estado { get; set; } = EstadoTicket.Abierto;
    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;
    public DateTime FechaActualizacion { get; set; } = DateTime.UtcNow;

    public int CreadorId { get; set; }
    public Usuario Creador { get; set; } = null!;

    public int? AsignadoAId { get; set; }
    public Usuario? AsignadoA { get; set; }

    public List<Comentario> Comentarios { get; set; } = new();
}