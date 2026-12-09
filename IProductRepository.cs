using CustomAdoNetService.DTOs;
using CustomAdoNetService.Models;

namespace CustomAdoNetService.Repositories
{
    public interface IProductRepository
    {
        List<Product> GetAllDisconnected();
        Task<Product?> GetByIdAsync(int id);
        Task<Product> CreateWithTransactionAsync(CreateProductDto dto);
        Task<bool> UpdateWithTransactionAsync(int id, UpdateProductDto dto);
        Task<bool> DeleteWithTransactionAsync(int id);
    }
}
