using Microsoft.EntityFrameworkCore;
using Api.Domain.Entities;

namespace Api.Application.Abstractions;

public interface IApplicationDbContext
{
    DbSet<Usuario> Usuarios { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
