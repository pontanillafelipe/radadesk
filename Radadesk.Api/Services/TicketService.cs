using Microsoft.EntityFrameworkCore;
using Radadesk.Api.Data;
using Radadesk.Api.DTOs;
using Radadesk.Api.Models;

namespace Radadesk.Api.Services;

public interface ITicketService
{
    Task<PagedResult<TicketDto>> ListarAsync(UsuarioActual usuario, TicketFiltroDto filtro);
    Task<ServiceResult<TicketDto>> ObtenerAsync(int id, UsuarioActual usuario);
    Task<ServiceResult<TicketDto>> CrearAsync(CrearTicketDto dto, UsuarioActual usuario);
    Task<ServiceResult<TicketDto>> ActualizarAsync(int id, ActualizarTicketDto dto, UsuarioActual usuario);
    Task<ServiceResult<TicketDto>> CambiarEstadoAsync(int id, CambiarEstadoDto dto, UsuarioActual usuario);
    Task<ServiceResult<bool>> EliminarAsync(int id, UsuarioActual usuario);
}

public class TicketService : ITicketService
{
    private readonly RadadeskDbContext _db;

    public TicketService(RadadeskDbContext db) => _db = db;

    public async Task<PagedResult<TicketDto>> ListarAsync(UsuarioActual usuario, TicketFiltroDto filtro)
    {
        var query = Visibles(usuario);

        if (filtro.Estado.HasValue)
            query = query.Where(t => t.Estado == filtro.Estado.Value);

        if (filtro.Prioridad.HasValue)
            query = query.Where(t => t.Prioridad == filtro.Prioridad.Value);

        var total = await query.CountAsync();

        var tickets = await query
            .OrderByDescending(t => t.FechaCreacion)
            .ThenByDescending(t => t.Id)
            .Skip((filtro.Pagina - 1) * filtro.TamanoPagina)
            .Take(filtro.TamanoPagina)
            .Include(t => t.Creador)
            .Include(t => t.AsignadoA)
            .ToListAsync();

        return new PagedResult<TicketDto>
        {
            Items = tickets.Select(Mapear).ToList(),
            Pagina = filtro.Pagina,
            TamanoPagina = filtro.TamanoPagina,
            Total = total,
            TotalPaginas = (int)Math.Ceiling(total / (double)filtro.TamanoPagina)
        };
    }

    public async Task<ServiceResult<TicketDto>> ObtenerAsync(int id, UsuarioActual usuario)
    {
        var ticket = await CargarAsync(id, usuario);
        return ticket is null
            ? ServiceResult<TicketDto>.NotFound("Ticket no encontrado.")
            : ServiceResult<TicketDto>.Ok(Mapear(ticket));
    }

    public async Task<ServiceResult<TicketDto>> CrearAsync(CrearTicketDto dto, UsuarioActual usuario)
    {
        var ticket = new Ticket
        {
            Titulo = dto.Titulo.Trim(),
            Descripcion = dto.Descripcion.Trim(),
            Prioridad = dto.Prioridad,
            CreadorId = usuario.Id
        };

        _db.Tickets.Add(ticket);
        await _db.SaveChangesAsync();
        await _db.Entry(ticket).Reference(t => t.Creador).LoadAsync();

        return ServiceResult<TicketDto>.Ok(Mapear(ticket));
    }

    public async Task<ServiceResult<TicketDto>> ActualizarAsync(
        int id, ActualizarTicketDto dto, UsuarioActual usuario)
    {
        var ticket = await CargarAsync(id, usuario);
        if (ticket is null)
            return ServiceResult<TicketDto>.NotFound("Ticket no encontrado.");

        if (ticket.Estado == EstadoTicket.Cerrado)
            return ServiceResult<TicketDto>.Conflict("No se puede editar un ticket cerrado.");

        ticket.Titulo = dto.Titulo.Trim();
        ticket.Descripcion = dto.Descripcion.Trim();
        ticket.Prioridad = dto.Prioridad;
        ticket.FechaActualizacion = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return ServiceResult<TicketDto>.Ok(Mapear(ticket));
    }

    public async Task<ServiceResult<TicketDto>> CambiarEstadoAsync(
        int id, CambiarEstadoDto dto, UsuarioActual usuario)
    {
        var ticket = await CargarAsync(id, usuario);
        if (ticket is null)
            return ServiceResult<TicketDto>.NotFound("Ticket no encontrado.");

        if (!usuario.EsAgente)
            return ServiceResult<TicketDto>.Forbidden("Solo un agente puede cambiar el estado.");

        if (!TransicionValida(ticket.Estado, dto.Estado))
            return ServiceResult<TicketDto>.Conflict(
                $"Transición no permitida: {ticket.Estado} → {dto.Estado}.");

        ticket.Estado = dto.Estado;
        ticket.FechaActualizacion = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return ServiceResult<TicketDto>.Ok(Mapear(ticket));
    }

    public async Task<ServiceResult<bool>> EliminarAsync(int id, UsuarioActual usuario)
    {
        var ticket = await Visibles(usuario).FirstOrDefaultAsync(t => t.Id == id);
        if (ticket is null)
            return ServiceResult<bool>.NotFound("Ticket no encontrado.");

        if (!usuario.EsAgente)
            return ServiceResult<bool>.Forbidden("Solo un agente puede eliminar tickets.");

        _db.Tickets.Remove(ticket);
        await _db.SaveChangesAsync();
        return ServiceResult<bool>.Ok(true);
    }

    // Un Usuario solo ve sus tickets; un Agente ve todos
    private IQueryable<Ticket> Visibles(UsuarioActual usuario)
    {
        var query = _db.Tickets.AsQueryable();
        return usuario.EsAgente ? query : query.Where(t => t.CreadorId == usuario.Id);
    }

    private Task<Ticket?> CargarAsync(int id, UsuarioActual usuario) =>
        Visibles(usuario)
            .Include(t => t.Creador)
            .Include(t => t.AsignadoA)
            .FirstOrDefaultAsync(t => t.Id == id);

    private static bool TransicionValida(EstadoTicket de, EstadoTicket a) => (de, a) switch
    {
        (EstadoTicket.Abierto, EstadoTicket.EnProgreso) => true,
        (EstadoTicket.EnProgreso, EstadoTicket.Cerrado) => true,
        (EstadoTicket.Cerrado, EstadoTicket.Abierto) => true,
        _ => false
    };

    private static TicketDto Mapear(Ticket t) => new()
    {
        Id = t.Id,
        Titulo = t.Titulo,
        Descripcion = t.Descripcion,
        Prioridad = t.Prioridad,
        Estado = t.Estado,
        CreadorId = t.CreadorId,
        CreadorNombre = t.Creador.Nombre,
        AsignadoAId = t.AsignadoAId,
        AsignadoANombre = t.AsignadoA?.Nombre,
        FechaCreacion = t.FechaCreacion,
        FechaActualizacion = t.FechaActualizacion
    };
}