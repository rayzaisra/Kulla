using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Kulla.Infrastructure.Data;

public class KullaDbContextFactory : IDesignTimeDbContextFactory<KullaDbContext>
{
    public KullaDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<KullaDbContext>()
            .UseSqlServer("Server=localhost,1433;Database=__DB_NAME__;Integrated Security=True;TrustServerCertificate=True;Encrypt=False")
            .Options;

        return new KullaDbContext(options);
    }
}

public class AuditLogDbContextFactory : IDesignTimeDbContextFactory<AuditLogDbContext>
{
    public AuditLogDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AuditLogDbContext>()
            .UseSqlServer("Server=localhost,1433;Database=__AUDIT_DB_NAME__;Integrated Security=True;TrustServerCertificate=True;Encrypt=False")
            .Options;

        return new AuditLogDbContext(options);
    }
}
