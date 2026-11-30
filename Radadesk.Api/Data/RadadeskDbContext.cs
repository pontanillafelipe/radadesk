using Microsoft.EntityFrameworkCore;
using Radadesk.Api.Models;

namespace Radadesk.Api.Data;

public class RadadeskDbContext : DbContext
{
    public RadadeskDbContext(DbContextOptions<RadadeskDbContext> options)
        : base(options) { }

    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<Comentario> Comentarios => Set<Comentario>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Usuario>()
            .HasIndex(u => u.Email).IsUnique();

        // Ticket tiene dos relaciones hacia Usuario, hay que indicarlas explícitamente
        modelBuilder.Entity<Ticket>()
            .HasOne(t => t.Creador).WithMany()
            .HasForeignKey(t => t.CreadorId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Ticket>()
            .HasOne(t => t.AsignadoA).WithMany()
            .HasForeignKey(t => t.AsignadoAId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Comentario>()
            .HasOne(c => c.Autor).WithMany()
            .HasForeignKey(c => c.AutorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}