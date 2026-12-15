using Asp.Versioning;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTenant.Api.Requests;
using MultiTenant.Core.Interfaces;

namespace MultiTenant.Api.Controllers
{
    [ApiController]
    [ApiVersion("1.0")]
    [Route("v{version:apiVersion}/categories/")]
    [Produces("application/json")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Policy = "Tenant")]
    public class CategoriesController : ControllerBase
    {
        private readonly ICategoryService _service;

        public CategoriesController(ICategoryService service)
        {
            _service = service;
        }

        [HttpGet]
        [ProducesResponseType(typeof(IReadOnlyList<Core.DTOs.Category>), 200)]
        public async Task<IActionResult> List()
        {
            return Ok(await _service.GetAllAsync());
        }

        [HttpPost]
        [ProducesResponseType(typeof(Core.DTOs.Category), 201)]
        [ProducesResponseType(400)]
        public async Task<IActionResult> CreateAsync(CreateCategoryRequest request)
        {
            var category = await _service.CreateAsync(request.Name);

            return Created(string.Empty, category);
        }
    }
}
