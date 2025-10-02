using Marketplace.Core.DTOs;
using Marketplace.Core.Entities;

namespace Marketplace.Core.Interfaces;

public interface IProductRepository
{
    // Product retrieval
    Task<Product?> GetProductWithVariantsAsync(int id);
    Task<PagedResult<ProductListDto>> GetProductsAsync(ProductSearchDto searchCriteria);
    Task<int> GetProductCountAsync(ProductSearchDto searchCriteria);
    
    // Product management
    Task<int> CreateProductAsync(Product product);
    Task UpdateProductAsync(Product product);
    Task DeleteProductAsync(int id);
    
    // Variant management
    Task<ProductVariant?> GetVariantAsync(int variantId);
    Task<int> CreateVariantAsync(ProductVariant variant);
    Task UpdateVariantAsync(ProductVariant variant);
    Task DeleteVariantAsync(int variantId);
    Task<bool> UpdateVariantStockAsync(int variantId, int newStock);
    
    // Low stock monitoring
    Task<IEnumerable<ProductVariant>> GetLowStockVariantsAsync(int threshold = 10);
    
    // Image management
    Task<int> CreateProductImageAsync(ProductImage image);
    Task UpdateProductImageAsync(ProductImage image);
    Task DeleteProductImageAsync(int imageId);
    Task<IEnumerable<ProductImage>> GetProductImagesAsync(int productId);
    
    // Category management
    Task<IEnumerable<Category>> GetCategoriesAsync();
    Task<Category?> GetCategoryAsync(int id);
    Task<int> CreateCategoryAsync(Category category);
    Task UpdateCategoryAsync(Category category);
    Task DeleteCategoryAsync(int id);
}