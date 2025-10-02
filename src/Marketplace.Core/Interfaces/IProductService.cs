using Marketplace.Core.DTOs;

namespace Marketplace.Core.Interfaces;

public interface IProductService
{
    // Product retrieval
    Task<ProductDto?> GetProductAsync(int id);
    Task<PagedResult<ProductListDto>> SearchProductsAsync(ProductSearchDto searchDto);
    
    // Product management (Admin)
    Task<int> CreateProductAsync(CreateProductDto dto);
    Task UpdateProductAsync(int id, UpdateProductDto dto);
    Task DeleteProductAsync(int id);
    
    // Variant management (Admin)
    Task<ProductVariantDto?> GetVariantAsync(int variantId);
    Task<int> CreateVariantAsync(int productId, CreateVariantDto dto);
    Task UpdateVariantAsync(int variantId, UpdateVariantDto dto);
    Task DeleteVariantAsync(int variantId);
    Task<bool> AdjustVariantStockAsync(int variantId, int adjustment, string reason);
    
    // Stock monitoring
    Task<IEnumerable<LowStockAlertDto>> GetLowStockAlertsAsync(int threshold = 10);
    Task<bool> ValidateStockAvailabilityAsync(int variantId, int quantity);
    
    // Image management (Admin)
    Task<int> UploadProductImageAsync(int productId, ImageUploadDto dto, Stream imageStream, string fileName, string contentType);
    Task UpdateProductImageAsync(int imageId, ImageUploadDto dto);
    Task DeleteProductImageAsync(int imageId);
    
    // Category management (Admin)
    Task<IEnumerable<CategoryDto>> GetCategoriesAsync();
    Task<CategoryDto?> GetCategoryAsync(int id);
    Task<int> CreateCategoryAsync(CreateCategoryDto dto);
    Task UpdateCategoryAsync(int id, CreateCategoryDto dto);
    Task DeleteCategoryAsync(int id);
}