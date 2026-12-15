using MultiTenant.Core.Interfaces;
using System.ComponentModel.DataAnnotations.Schema;

namespace MultiTenant.Core.Entities
{
    [Table("Category")]
    public class Category
        : BaseEntity, ITenantable
    {
        public string Name { get; set; } = string.Empty;

        public bool IsActive { get; set; }

        public DateTime Created { get; set; }

        public ICollection<Product> Products { get; set; } = new List<Product>();

        public string TenantId { get; set; } = string.Empty;
    }
}
