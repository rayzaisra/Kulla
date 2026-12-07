using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Kulla.Infrastructure.Data;

public class KullaDbContextFactory : IDesignTimeDbContextFactory<KullaDbContext>
{
    public KullaDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<KullaDbContext>()
            .UseSqlServer("Server=localhost,1433;Database=kulla_db;Integrated Security=True;TrustServerCertificate=True;Encrypt=False")
            .Options;

        return new KullaDbContext(options);
    }
}

public class AuditLogDbContextFactory : IDesignTimeDbContextFactory<AuditLogDbContext>
{
    public AuditLogDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AuditLogDbContext>()
            .UseSqlServer("Server=localhost,1433;Database=kulla_log_db;Integrated Security=True;TrustServerCertificate=True;Encrypt=False")
            .Options;

        return new AuditLogDbContext(options);
    }
}
