using MultiTenant.Core.DTOs;

namespace MultiTenant.Core.Interfaces
{
    public interface ICategoryService
    {
        Task<Category> CreateAsync(string name);

        Task<IReadOnlyList<Category>> GetAllAsync();
    }
}
