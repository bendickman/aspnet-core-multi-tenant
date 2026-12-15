using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MultiTenant.Infrastructure.Persistence
{
    /// <summary>
    /// Lets `dotnet ef` create the context without starting the API, which needs tenant
    /// configuration and migrates every tenant database on start-up.
    /// </summary>
    public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
    {
        public ApplicationDbContext CreateDbContext(string[] args)
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseSqlServer(
                    "Server=(localdb)\\MSSQLLocalDB;Database=MultiTenant_DesignTime;Trusted_Connection=True;TrustServerCertificate=True",
                    sql => sql.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName))
                .Options;

            return new ApplicationDbContext(options);
        }
    }
}
