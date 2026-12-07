using Microsoft.EntityFrameworkCore;

using Kulla.Application.Interfaces.Repositories;
using Kulla.Domain.Entities;
using Kulla.Infrastructure.Data;

namespace Kulla.Infrastructure.Repositories.Management;

public class RfDefaultValueRepository : IRfDefaultValueRepository
{
    private readonly KullaDbContext _context;

    public RfDefaultValueRepository(KullaDbContext context) => _context = context;

    public Task<rf_default_value?> GetByCodeAsync(
        string code,
        CancellationToken cancellationToken = default)
        => _context.rf_default_value.FirstOrDefaultAsync(
            e => e.def_code == code && e.isDeleted != true,
            cancellationToken);
}
