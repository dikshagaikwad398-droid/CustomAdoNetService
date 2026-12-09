using Microsoft.AspNetCore.Mvc;
using CustomAdoNetService.DTOs;
using CustomAdoNetService.Models;
using CustomAdoNetService.Repositories;
using CustomAdoNetService.Services;

namespace CustomAdoNetService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    public class ProductsController : ControllerBase
    {
        private readonly IProductRepository _repository;
        private readonly ICacheService _cache;
        private const string AllProductsCacheKey = "products:all";

        public ProductsController(IProductRepository repository, ICacheService cache)
        {
            _repository = repository;
            _cache = cache;
        }

        // ENDPOINT 1: GET /api/products (Disconnected DataSet + Configurable Cache)
        [HttpGet]
        public IActionResult GetAll()
        {
            var cachedProducts = _cache.Get<List<Product>>(AllProductsCacheKey);
            if (cachedProducts != null)
            {
                return Ok(new
                {
                    Source = "MemoryCache",
                    Count = cachedProducts.Count,
                    Data = cachedProducts
                });
            }

            var products = _repository.GetAllDisconnected();
            _cache.Set(AllProductsCacheKey, products);

            return Ok(new
            {
                Source = "SQLServer_DisconnectedDataSet",
                Count = products.Count,
                Data = products
            });
        }

        // ENDPOINT 2: GET /api/products/{id} (Connected Parameterized Query + Item Cache)
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            string itemCacheKey = $"products:{id}";
            var cachedProduct = _cache.Get<Product>(itemCacheKey);
            if (cachedProduct != null)
            {
                return Ok(new { Source = "MemoryCache", Data = cachedProduct });
            }

            var product = await _repository.GetByIdAsync(id);
            if (product == null)
            {
                return NotFound(new { Message = $"Product with ID {id} not found." });
            }

            _cache.Set(itemCacheKey, product);
            return Ok(new { Source = "SQLServer_ConnectedReader", Data = product });
        }

        // ENDPOINT 3: POST /api/products (Multi-Table Transaction + Cache Invalidation)
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateProductDto dto)
        {
            var createdProduct = await _repository.CreateWithTransactionAsync(dto);

            _cache.Remove(AllProductsCacheKey);

            return CreatedAtAction(nameof(GetById), new { id = createdProduct.Id }, new
            {
                Message = "Product created and audit log committed atomically.",
                Data = createdProduct
            });
        }

        // ENDPOINT 4: PUT /api/products/{id} (Multi-Table Transaction + Cache Invalidation)
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateProductDto dto)
        {
            bool updated = await _repository.UpdateWithTransactionAsync(id, dto);
            if (!updated)
            {
                return NotFound(new { Message = $"Product with ID {id} not found." });
            }

            _cache.Remove(AllProductsCacheKey);
            _cache.Remove($"products:{id}");

            return Ok(new { Message = $"Product ID {id} updated and logged atomically." });
        }

        // ENDPOINT 5: DELETE /api/products/{id} (Multi-Table Transaction + Cache Invalidation)
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            bool deleted = await _repository.DeleteWithTransactionAsync(id);
            if (!deleted)
            {
                return NotFound(new { Message = $"Product with ID {id} not found." });
            }

            _cache.Remove(AllProductsCacheKey);
            _cache.Remove($"products:{id}");

            return Ok(new { Message = $"Product ID {id} deleted and logged atomically." });
        }
    }
}
