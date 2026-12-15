using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using MultiTenant.Core.Entities;
using MultiTenant.Core.Interfaces;
using MultiTenant.Core.Settings;

namespace MultiTenant.Infrastructure.Persistence
{
    public class ApplicationDbContext : IdentityDbContext<IdentityUser>
    {
        public Tenant Tenant { get; set; }
        private readonly ITenantService _tenantService;

        public ApplicationDbContext(
            DbContextOptions options, 
            ITenantService tenantService) 
            : base(options)
        {
            _tenantService = tenantService;
            Tenant = _tenantService.GetTenant();
        }

        public ApplicationDbContext(DbContextOptions options)
            : base(options)
        {
        }

        public ApplicationDbContext() { }

        /// <summary>
        /// The tenant for this request. Query filters read it per context instance,
        /// so each request only sees its own tenant's rows. With no tenant, filters match nothing.
        /// </summary>
        public string? CurrentTenantId => Tenant?.Id;

        public DbSet<Product> Products { get; set; }

        public DbSet<Category> Categories { get; set; }

        public DbSet<RefreshToken> RefreshTokens { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<Product>(product =>
            {
                product.HasOne(p => p.Category).WithMany(c => c.Products).HasForeignKey(c => c.CategoryId);

                product.Property(p => p.Rate).HasColumnType("decimal(10,2)");

                product.Property(p => p.TenantId).HasMaxLength(64).IsRequired();
                product.HasIndex(p => p.TenantId);
                product.HasQueryFilter(p => p.TenantId == CurrentTenantId);
            });

            modelBuilder.Entity<RefreshToken>().Property(r => r.Id).HasDefaultValueSql("NEWID()");

            modelBuilder.Entity<Category>(category =>
            {
                category.HasMany(c => c.Products).WithOne(c => c.Category).HasForeignKey(c => c.CategoryId);

                category.Property(c => c.TenantId).HasMaxLength(64).IsRequired();
                category.HasIndex(c => c.TenantId);
                category.HasQueryFilter(c => c.TenantId == CurrentTenantId);
            });
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            var tenantConnectionString = _tenantService?.GetConnectionString();

            if (!string.IsNullOrEmpty(tenantConnectionString))
            {
                var DBProvider = _tenantService!.GetDatabaseProvider();

                if (DBProvider.ToLower() == "mssql")
                {
                    optionsBuilder.UseSqlServer(tenantConnectionString);
                }
            }

            base.OnConfiguring(optionsBuilder);
        }

        public override int SaveChanges(bool acceptAllChangesOnSuccess)
        {
            StampTenant();
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }

        public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
        {
            StampTenant();
            return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }

        /// <summary>
        /// New tenant-owned rows always belong to the current tenant, and existing rows can't be moved to another one.
        /// </summary>
        private void StampTenant()
        {
            foreach (var entry in ChangeTracker.Entries<ITenantable>())
            {
                switch (entry.State)
                {
                    case EntityState.Added:
                        entry.Entity.TenantId = CurrentTenantId
                            ?? throw new InvalidOperationException("Cannot save tenant-owned data without a tenant.");
                        break;
                    case EntityState.Modified:
                        entry.Property(e => e.TenantId).IsModified = false;
                        break;
                }
            }
        }
    }
}
