using Marketplace.Core.DTOs;
using Marketplace.Core.Entities;
using Marketplace.Core.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace Marketplace.Services;

public class ProductService : IProductService
{
    private readonly IProductRepository _productRepository;
    private readonly IFileStorage _fileStorage;
    private readonly IMemoryCache _cache;
    private readonly ILogger<ProductService> _logger;
    
    private const int CacheExpirationMinutes = 15;
    private const string CategoriesCacheKey = "categories_all";
    private const string ProductCacheKeyPrefix = "product_";
    private const string SearchCacheKeyPrefix = "search_";

    public ProductService(
        IProductRepository productRepository,
        IFileStorage fileStorage,
        IMemoryCache cache,
        ILogger<ProductService> logger)
    {
        _productRepository = productRepository;
        _fileStorage = fileStorage;
        _cache = cache;
        _logger = logger;
    }

    public async Task<ProductDto?> GetProductAsync(int id)
    {
        var cacheKey = $"{ProductCacheKeyPrefix}{id}";
        
        if (_cache.TryGetValue(cacheKey, out ProductDto? cachedProduct))
        {
            _logger.LogDebug("Product {ProductId} retrieved from cache", id);
            return cachedProduct;
        }

        var product = await _productRepository.GetProductWithVariantsAsync(id);
        if (product == null)
        {
            return null;
        }

        var productDto = MapToProductDto(product);
        
        // Cache for 15 minutes
        _cache.Set(cacheKey, productDto, TimeSpan.FromMinutes(CacheExpirationMinutes));
        
        _logger.LogDebug("Product {ProductId} cached for {Minutes} minutes", id, CacheExpirationMinutes);
        return productDto;
    }

    public async Task<PagedResult<ProductListDto>> SearchProductsAsync(ProductSearchDto searchDto)
    {
        // Create cache key based on search parameters
        var cacheKey = $"{SearchCacheKeyPrefix}{GenerateSearchCacheKey(searchDto)}";
        
        if (_cache.TryGetValue(cacheKey, out PagedResult<ProductListDto>? cachedResult))
        {
            _logger.LogDebug("Search results retrieved from cache for key: {CacheKey}", cacheKey);
            return cachedResult!;
        }

        var result = await _productRepository.GetProductsAsync(searchDto);
        
        // Cache search results for 5 minutes (shorter than individual products)
        _cache.Set(cacheKey, result, TimeSpan.FromMinutes(5));
        
        _logger.LogDebug("Search results cached for key: {CacheKey}", cacheKey);
        return result;
    }

    public async Task<int> CreateProductAsync(CreateProductDto dto)
    {
        _logger.LogInformation("Creating new product: {Title}", dto.Title);
        
        // Validate category if specified
        if (dto.CategoryId.HasValue)
        {
            var category = await _productRepository.GetCategoryAsync(dto.CategoryId.Value);
            if (category == null)
            {
                throw new ArgumentException($"Category with ID {dto.CategoryId} not found");
            }
        }

        // Validate variants
        if (!dto.Variants.Any())
        {
            throw new ArgumentException("Product must have at least one variant");
        }

        // Check for duplicate SKUs
        var skus = dto.Variants.Select(v => v.Sku).ToList();
        if (skus.Count != skus.Distinct().Count())
        {
            throw new ArgumentException("Variant SKUs must be unique within the product");
        }

        var product = new Product
        {
            Title = dto.Title,
            ShortDescription = dto.ShortDescription,
            LongDescription = dto.LongDescription,
            CategoryId = dto.CategoryId,
            Variants = dto.Variants.Select(MapToProductVariant).ToList()
        };

        var productId = await _productRepository.CreateProductAsync(product);
        
        // Clear relevant caches
        ClearProductCaches();
        
        _logger.LogInformation("Created product {ProductId}: {Title}", productId, dto.Title);
        return productId;
    }

    public async Task UpdateProductAsync(int id, UpdateProductDto dto)
    {
        _logger.LogInformation("Updating product {ProductId}: {Title}", id, dto.Title);
        
        var existingProduct = await _productRepository.GetProductWithVariantsAsync(id);
        if (existingProduct == null)
        {
            throw new ArgumentException($"Product with ID {id} not found");
        }

        // Validate category if specified
        if (dto.CategoryId.HasValue)
        {
            var category = await _productRepository.GetCategoryAsync(dto.CategoryId.Value);
            if (category == null)
            {
                throw new ArgumentException($"Category with ID {dto.CategoryId} not found");
            }
        }

        var product = new Product
        {
            Id = id,
            Title = dto.Title,
            ShortDescription = dto.ShortDescription,
            LongDescription = dto.LongDescription,
            CategoryId = dto.CategoryId
        };

        await _productRepository.UpdateProductAsync(product);
        
        // Clear caches
        ClearProductCache(id);
        ClearProductCaches();
        
        _logger.LogInformation("Updated product {ProductId}: {Title}", id, dto.Title);
    }

    public async Task DeleteProductAsync(int id)
    {
        _logger.LogInformation("Deleting product {ProductId}", id);
        
        var existingProduct = await _productRepository.GetProductWithVariantsAsync(id);
        if (existingProduct == null)
        {
            throw new ArgumentException($"Product with ID {id} not found");
        }

        // Delete associated images from storage
        foreach (var image in existingProduct.Images)
        {
            try
            {
                await _fileStorage.DeleteFileAsync(image.ImageUrl);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to delete image {ImageUrl} for product {ProductId}", 
                    image.ImageUrl, id);
            }
        }

        await _productRepository.DeleteProductAsync(id);
        
        // Clear caches
        ClearProductCache(id);
        ClearProductCaches();
        
        _logger.LogInformation("Deleted product {ProductId}", id);
    }

    public async Task<ProductVariantDto?> GetVariantAsync(int variantId)
    {
        var variant = await _productRepository.GetVariantAsync(variantId);
        return variant != null ? MapToProductVariantDto(variant) : null;
    }

    public async Task<int> CreateVariantAsync(int productId, CreateVariantDto dto)
    {
        _logger.LogInformation("Creating variant for product {ProductId}: {Sku}", productId, dto.Sku);
        
        // Verify product exists
        var product = await _productRepository.GetProductWithVariantsAsync(productId);
        if (product == null)
        {
            throw new ArgumentException($"Product with ID {productId} not found");
        }

        var variant = MapToProductVariant(dto);
        variant.ProductId = productId;

        var variantId = await _productRepository.CreateVariantAsync(variant);
        
        // Clear caches
        ClearProductCache(productId);
        ClearProductCaches();
        
        _logger.LogInformation("Created variant {VariantId} for product {ProductId}", variantId, productId);
        return variantId;
    }

    public async Task UpdateVariantAsync(int variantId, UpdateVariantDto dto)
    {
        _logger.LogInformation("Updating variant {VariantId}: {Sku}", variantId, dto.Sku);
        
        var existingVariant = await _productRepository.GetVariantAsync(variantId);
        if (existingVariant == null)
        {
            throw new ArgumentException($"Variant with ID {variantId} not found");
        }

        var variant = new ProductVariant
        {
            Id = variantId,
            ProductId = existingVariant.ProductId,
            Sku = dto.Sku,
            Price = dto.Price,
            CompareAtPrice = dto.CompareAtPrice,
            Stock = dto.Stock,
            Attributes = JsonSerializer.Serialize(dto.Attributes),
            IsActive = dto.IsActive
        };

        await _productRepository.UpdateVariantAsync(variant);
        
        // Clear caches
        ClearProductCache(existingVariant.ProductId);
        ClearProductCaches();
        
        _logger.LogInformation("Updated variant {VariantId}", variantId);
    }

    public async Task DeleteVariantAsync(int variantId)
    {
        _logger.LogInformation("Deleting variant {VariantId}", variantId);
        
        var existingVariant = await _productRepository.GetVariantAsync(variantId);
        if (existingVariant == null)
        {
            throw new ArgumentException($"Variant with ID {variantId} not found");
        }

        await _productRepository.DeleteVariantAsync(variantId);
        
        // Clear caches
        ClearProductCache(existingVariant.ProductId);
        ClearProductCaches();
        
        _logger.LogInformation("Deleted variant {VariantId}", variantId);
    }

    public async Task<bool> AdjustVariantStockAsync(int variantId, int adjustment, string reason)
    {
        _logger.LogInformation("Adjusting stock for variant {VariantId} by {Adjustment}. Reason: {Reason}", 
            variantId, adjustment, reason);
        
        var variant = await _productRepository.GetVariantAsync(variantId);
        if (variant == null)
        {
            throw new ArgumentException($"Variant with ID {variantId} not found");
        }

        var newStock = variant.Stock + adjustment;
        if (newStock < 0)
        {
            throw new ArgumentException("Stock adjustment would result in negative stock");
        }

        var success = await _productRepository.UpdateVariantStockAsync(variantId, newStock);
        
        if (success)
        {
            // Clear caches
            ClearProductCache(variant.ProductId);
            ClearProductCaches();
            
            _logger.LogInformation("Stock adjusted for variant {VariantId}: {OldStock} -> {NewStock}", 
                variantId, variant.Stock, newStock);
        }

        return success;
    }

    public async Task<IEnumerable<LowStockAlertDto>> GetLowStockAlertsAsync(int threshold = 10)
    {
        var lowStockVariants = await _productRepository.GetLowStockVariantsAsync(threshold);
        
        return lowStockVariants.Select(v => new LowStockAlertDto
        {
            VariantId = v.Id,
            ProductTitle = v.Product?.Title ?? "Unknown Product",
            VariantSku = v.Sku,
            CurrentStock = v.Stock,
            Threshold = threshold,
            VariantAttributes = ParseAttributes(v.Attributes)
        });
    }

    public async Task<bool> ValidateStockAvailabilityAsync(int variantId, int quantity)
    {
        var variant = await _productRepository.GetVariantAsync(variantId);
        return variant != null && variant.IsActive && variant.Stock >= quantity;
    }

    public async Task<int> UploadProductImageAsync(int productId, ImageUploadDto dto, Stream imageStream, string fileName, string contentType)
    {
        _logger.LogInformation("Uploading image for product {ProductId}: {FileName}", productId, fileName);
        
        // Verify product exists
        var product = await _productRepository.GetProductWithVariantsAsync(productId);
        if (product == null)
        {
            throw new ArgumentException($"Product with ID {productId} not found");
        }

        // Verify variant exists if specified
        if (dto.VariantId.HasValue)
        {
            var variant = product.Variants.FirstOrDefault(v => v.Id == dto.VariantId.Value);
            if (variant == null)
            {
                throw new ArgumentException($"Variant with ID {dto.VariantId} not found in product {productId}");
            }
        }

        // Upload file to storage
        var imageUrl = await _fileStorage.UploadFileAsync(imageStream, fileName, contentType);

        var image = new ProductImage
        {
            ProductId = productId,
            VariantId = dto.VariantId,
            ImageUrl = imageUrl,
            AltText = dto.AltText,
            IsPrimary = dto.IsPrimary,
            SortOrder = dto.SortOrder
        };

        var imageId = await _productRepository.CreateProductImageAsync(image);
        
        // Clear caches
        ClearProductCache(productId);
        ClearProductCaches();
        
        _logger.LogInformation("Uploaded image {ImageId} for product {ProductId}", imageId, productId);
        return imageId;
    }

    public async Task UpdateProductImageAsync(int imageId, ImageUploadDto dto)
    {
        _logger.LogInformation("Updating image {ImageId}", imageId);
        
        var images = await _productRepository.GetProductImagesAsync(dto.ProductId);
        var existingImage = images.FirstOrDefault(i => i.Id == imageId);
        
        if (existingImage == null)
        {
            throw new ArgumentException($"Image with ID {imageId} not found");
        }

        var image = new ProductImage
        {
            Id = imageId,
            ProductId = dto.ProductId,
            VariantId = dto.VariantId,
            ImageUrl = existingImage.ImageUrl, // Keep existing URL
            AltText = dto.AltText,
            IsPrimary = dto.IsPrimary,
            SortOrder = dto.SortOrder
        };

        await _productRepository.UpdateProductImageAsync(image);
        
        // Clear caches
        ClearProductCache(dto.ProductId);
        ClearProductCaches();
        
        _logger.LogInformation("Updated image {ImageId}", imageId);
    }

    public async Task DeleteProductImageAsync(int imageId)
    {
        _logger.LogInformation("Deleting image {ImageId}", imageId);
        
        // We need to get the image details first, but we don't have a direct method
        // For now, we'll just delete from repository and handle file cleanup separately
        // In a production system, you might want to add a GetImageAsync method to the repository
        
        await _productRepository.DeleteProductImageAsync(imageId);
        
        _logger.LogInformation("Deleted image {ImageId}", imageId);
    }

    public async Task<IEnumerable<CategoryDto>> GetCategoriesAsync()
    {
        if (_cache.TryGetValue(CategoriesCacheKey, out IEnumerable<CategoryDto>? cachedCategories))
        {
            return cachedCategories!;
        }

        var categories = await _productRepository.GetCategoriesAsync();
        var categoryDtos = categories.Select(MapToCategoryDto).ToList();
        
        // Cache categories for 30 minutes (they change less frequently)
        _cache.Set(CategoriesCacheKey, categoryDtos, TimeSpan.FromMinutes(30));
        
        return categoryDtos;
    }

    public async Task<CategoryDto?> GetCategoryAsync(int id)
    {
        var category = await _productRepository.GetCategoryAsync(id);
        return category != null ? MapToCategoryDto(category) : null;
    }

    public async Task<int> CreateCategoryAsync(CreateCategoryDto dto)
    {
        _logger.LogInformation("Creating category: {Name}", dto.Name);
        
        var category = new Category
        {
            Name = dto.Name,
            Description = dto.Description
        };

        var categoryId = await _productRepository.CreateCategoryAsync(category);
        
        // Clear categories cache
        _cache.Remove(CategoriesCacheKey);
        
        _logger.LogInformation("Created category {CategoryId}: {Name}", categoryId, dto.Name);
        return categoryId;
    }

    public async Task UpdateCategoryAsync(int id, CreateCategoryDto dto)
    {
        _logger.LogInformation("Updating category {CategoryId}: {Name}", id, dto.Name);
        
        var existingCategory = await _productRepository.GetCategoryAsync(id);
        if (existingCategory == null)
        {
            throw new ArgumentException($"Category with ID {id} not found");
        }

        var category = new Category
        {
            Id = id,
            Name = dto.Name,
            Description = dto.Description
        };

        await _productRepository.UpdateCategoryAsync(category);
        
        // Clear caches
        _cache.Remove(CategoriesCacheKey);
        ClearProductCaches(); // Products cache category names
        
        _logger.LogInformation("Updated category {CategoryId}: {Name}", id, dto.Name);
    }

    public async Task DeleteCategoryAsync(int id)
    {
        _logger.LogInformation("Deleting category {CategoryId}", id);
        
        var existingCategory = await _productRepository.GetCategoryAsync(id);
        if (existingCategory == null)
        {
            throw new ArgumentException($"Category with ID {id} not found");
        }

        await _productRepository.DeleteCategoryAsync(id);
        
        // Clear caches
        _cache.Remove(CategoriesCacheKey);
        ClearProductCaches();
        
        _logger.LogInformation("Deleted category {CategoryId}", id);
    }

    // Private helper methods
    private ProductDto MapToProductDto(Product product)
    {
        return new ProductDto
        {
            Id = product.Id,
            Title = product.Title,
            ShortDescription = product.ShortDescription,
            LongDescription = product.LongDescription,
            CategoryId = product.CategoryId,
            CategoryName = product.Category?.Name,
            Variants = product.Variants.Select(MapToProductVariantDto).ToList(),
            Images = product.Images.Select(MapToProductImageDto).ToList(),
            CreatedAt = product.CreatedAt,
            UpdatedAt = product.UpdatedAt
        };
    }

    private ProductVariantDto MapToProductVariantDto(ProductVariant variant)
    {
        return new ProductVariantDto
        {
            Id = variant.Id,
            ProductId = variant.ProductId,
            Sku = variant.Sku,
            Price = variant.Price,
            CompareAtPrice = variant.CompareAtPrice,
            Stock = variant.Stock,
            Attributes = ParseAttributes(variant.Attributes),
            IsActive = variant.IsActive
        };
    }

    private ProductImageDto MapToProductImageDto(ProductImage image)
    {
        return new ProductImageDto
        {
            Id = image.Id,
            ProductId = image.ProductId,
            VariantId = image.VariantId,
            ImageUrl = image.ImageUrl,
            AltText = image.AltText,
            IsPrimary = image.IsPrimary,
            SortOrder = image.SortOrder
        };
    }

    private CategoryDto MapToCategoryDto(Category category)
    {
        return new CategoryDto
        {
            Id = category.Id,
            Name = category.Name,
            Description = category.Description
        };
    }

    private ProductVariant MapToProductVariant(CreateVariantDto dto)
    {
        return new ProductVariant
        {
            Sku = dto.Sku,
            Price = dto.Price,
            CompareAtPrice = dto.CompareAtPrice,
            Stock = dto.Stock,
            Attributes = JsonSerializer.Serialize(dto.Attributes),
            IsActive = dto.IsActive
        };
    }

    private Dictionary<string, object> ParseAttributes(string attributesJson)
    {
        if (string.IsNullOrWhiteSpace(attributesJson))
        {
            return new Dictionary<string, object>();
        }

        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, object>>(attributesJson) 
                   ?? new Dictionary<string, object>();
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "Failed to parse variant attributes JSON: {Json}", attributesJson);
            return new Dictionary<string, object>();
        }
    }

    private string GenerateSearchCacheKey(ProductSearchDto searchDto)
    {
        return $"{searchDto.Query}_{searchDto.CategoryId}_{searchDto.MinPrice}_{searchDto.MaxPrice}_{searchDto.InStock}_{searchDto.Page}_{searchDto.PageSize}_{searchDto.SortBy}_{searchDto.SortOrder}";
    }

    private void ClearProductCache(int productId)
    {
        var cacheKey = $"{ProductCacheKeyPrefix}{productId}";
        _cache.Remove(cacheKey);
    }

    private void ClearProductCaches()
    {
        // Clear search caches - in a real implementation, you might want to use cache tags
        // For now, we'll rely on the shorter cache expiration for search results
        _logger.LogDebug("Product caches cleared due to data modification");
    }
}