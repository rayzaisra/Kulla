using Kulla.Domain.Entities;

namespace Kulla.Application.Interfaces.Repositories;

public interface IRfDefaultValueRepository
{
    Task<rf_default_value?> GetByCodeAsync(string code, CancellationToken cancellationToken = default);
}
