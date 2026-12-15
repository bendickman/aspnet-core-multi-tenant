using HashidsNet;
using Microsoft.EntityFrameworkCore;
using MultiTenant.Core.DTOs;
using MultiTenant.Core.Interfaces;
using MultiTenant.Infrastructure.Persistence;

namespace MultiTenant.Infrastructure.Services
{
    public class CategoryService
        : ICategoryService
    {
        private readonly ApplicationDbContext _context;
        private readonly IHashids _hashids;

        public CategoryService(
            ApplicationDbContext context,
            IHashids hashids)
        {
            _context = context;
            _hashids = hashids;
        }

        public async Task<Category> CreateAsync(string name)
        {
            var category = new Core.Entities.Category
            {
                Name = name,
                IsActive = true,
                Created = DateTime.UtcNow,
            };

            _context.Categories.Add(category);
            await _context.SaveChangesAsync();

            return ToDto(category);
        }

        public async Task<IReadOnlyList<Category>> GetAllAsync()
        {
            var categories = await _context
                .Categories
                .AsNoTracking()
                .OrderBy(c => c.Name)
                .ToListAsync();

            return categories
                .Select(ToDto)
                .ToList();
        }

        private Category ToDto(Core.Entities.Category category) => new()
        {
            Id = _hashids.Encode(category.Id),
            Name = category.Name,
            IsActive = category.IsActive,
        };
    }
}
