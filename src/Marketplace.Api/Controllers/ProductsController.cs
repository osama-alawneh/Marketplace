using Marketplace.Core.DTOs;
using Marketplace.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Marketplace.Api.Controllers;

/// <summary>
/// Products controller providing product catalog functionality including search, filtering,
/// and admin management capabilities for products, variants, and categories.
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly IProductService _productService;
    private readonly ILogger<ProductsController> _logger;

    public ProductsController(IProductService productService, ILogger<ProductsController> logger)
    {
        _productService = productService;
        _logger = logger;
    }

    /// <summary>
    /// Searches and retrieves products with filtering, pagination, and sorting.
    /// </summary>
    /// <param name="searchDto">Search criteria including query, filters, and pagination</param>
    /// <returns>Paginated list of products matching the search criteria</returns>
    [HttpGet("search")]
    public async Task<ActionResult<ApiResponse<PagedResult<ProductListDto>>>> SearchProducts([FromQuery] ProductSearchDto searchDto)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ApiResponse<PagedResult<ProductListDto>>.ValidationErrorResult(
                    ModelState.ToDictionary(
                        kvp => kvp.Key,
                        kvp => kvp.Value?.Errors.Select(e => e.ErrorMessage).ToArray() ?? Array.Empty<string>()
                    )));
            }

            // Validate pagination parameters
            if (searchDto.Page < 1)
                searchDto.Page = 1;
            
            if (searchDto.PageSize < 1 || searchDto.PageSize > 100)
                searchDto.PageSize = 20;

            var result = await _productService.SearchProductsAsync(searchDto);
            
            _logger.LogDebug("Product search completed: {TotalCount} products found", result.TotalCount);
            
            return Ok(ApiResponse<PagedResult<ProductListDto>>.SuccessResult(result));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching products");
            return StatusCode(500, ApiResponse<PagedResult<ProductListDto>>.ErrorResult("An internal error occurred"));
        }
    }

    /// <summary>
    /// Gets a specific product by ID with all variants and images.
    /// </summary>
    /// <param name="id">Product ID</param>
    /// <returns>Product details including variants and images</returns>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiResponse<ProductDto>>> GetProduct(int id)
    {
        try
        {
            if (id <= 0)
            {
                return BadRequest(ApiResponse<ProductDto>.ErrorResult("Invalid product ID"));
            }

            var product = await _productService.GetProductAsync(id);
            
            if (product == null)
            {
                return NotFound(ApiResponse<ProductDto>.ErrorResult("Product not found"));
            }

            return Ok(ApiResponse<ProductDto>.SuccessResult(product));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving product {ProductId}", id);
            return StatusCode(500, ApiResponse<ProductDto>.ErrorResult("An internal error occurred"));
        }
    }

    /// <summary>
    /// Gets a specific product variant by ID.
    /// </summary>
    /// <param name="id">Product ID</param>
    /// <param name="variantId">Variant ID</param>
    /// <returns>Product variant details</returns>
    [HttpGet("{id:int}/variants/{variantId:int}")]
    public async Task<ActionResult<ApiResponse<ProductVariantDto>>> GetVariant(int id, int variantId)
    {
        try
        {
            if (id <= 0)
            {
                return BadRequest(ApiResponse<ProductVariantDto>.ErrorResult("Invalid product ID"));
            }
            
            if (variantId <= 0)
            {
                return BadRequest(ApiResponse<ProductVariantDto>.ErrorResult("Invalid variant ID"));
            }

            // First verify the product exists
            var product = await _productService.GetProductAsync(id);
            if (product == null)
            {
                return NotFound(ApiResponse<ProductVariantDto>.ErrorResult("Product not found"));
            }

            var variant = await _productService.GetVariantAsync(variantId);
            
            if (variant == null)
            {
                return NotFound(ApiResponse<ProductVariantDto>.ErrorResult("Variant not found"));
            }

            // Verify the variant belongs to the specified product
            if (variant.ProductId != id)
            {
                return NotFound(ApiResponse<ProductVariantDto>.ErrorResult("Variant not found in this product"));
            }

            return Ok(ApiResponse<ProductVariantDto>.SuccessResult(variant));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving variant {VariantId} for product {ProductId}", variantId, id);
            return StatusCode(500, ApiResponse<ProductVariantDto>.ErrorResult("An internal error occurred"));
        }
    }

    /// <summary>
    /// Validates stock availability for a specific variant and quantity.
    /// </summary>
    /// <param name="id">Product ID</param>
    /// <param name="variantId">Variant ID</param>
    /// <param name="quantity">Requested quantity</param>
    /// <returns>Stock availability status</returns>
    [HttpGet("{id:int}/variants/{variantId:int}/stock")]
    public async Task<ActionResult<ApiResponse<bool>>> CheckStock(int id, int variantId, [FromQuery] int quantity = 1)
    {
        try
        {
            if (id <= 0)
            {
                return BadRequest(ApiResponse<bool>.ErrorResult("Invalid product ID"));
            }
            
            if (variantId <= 0)
            {
                return BadRequest(ApiResponse<bool>.ErrorResult("Invalid variant ID"));
            }

            if (quantity <= 0)
            {
                return BadRequest(ApiResponse<bool>.ErrorResult("Quantity must be greater than 0"));
            }

            // Verify the product and variant exist and are related
            var product = await _productService.GetProductAsync(id);
            if (product == null)
            {
                return NotFound(ApiResponse<bool>.ErrorResult("Product not found"));
            }

            var variant = await _productService.GetVariantAsync(variantId);
            if (variant == null || variant.ProductId != id)
            {
                return NotFound(ApiResponse<bool>.ErrorResult("Variant not found in this product"));
            }

            var isAvailable = await _productService.ValidateStockAvailabilityAsync(variantId, quantity);
            
            return Ok(ApiResponse<bool>.SuccessResult(isAvailable));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking stock for variant {VariantId} in product {ProductId}", variantId, id);
            return StatusCode(500, ApiResponse<bool>.ErrorResult("An internal error occurred"));
        }
    }

    // Admin-only endpoints below this point

    /// <summary>
    /// Creates a new product with variants. Admin only.
    /// </summary>
    /// <param name="dto">Product creation data</param>
    /// <returns>Created product ID</returns>
    [HttpPost]
    [Authorize]
    public async Task<ActionResult<ApiResponse<int>>> CreateProduct([FromBody] CreateProductDto dto)
    {
        try
        {
            if (!IsAdmin())
            {
                return Forbid();
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(ApiResponse<int>.ValidationErrorResult(
                    ModelState.ToDictionary(
                        kvp => kvp.Key,
                        kvp => kvp.Value?.Errors.Select(e => e.ErrorMessage).ToArray() ?? Array.Empty<string>()
                    )));
            }

            var productId = await _productService.CreateProductAsync(dto);
            
            _logger.LogInformation("Product created by admin {UserId}: {ProductId}", GetCurrentUserId(), productId);
            
            return CreatedAtAction(nameof(GetProduct), new { id = productId }, 
                ApiResponse<int>.SuccessResult(productId));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse<int>.ErrorResult(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating product");
            return StatusCode(500, ApiResponse<int>.ErrorResult("An internal error occurred"));
        }
    }

    /// <summary>
    /// Updates an existing product. Admin only.
    /// </summary>
    /// <param name="id">Product ID</param>
    /// <param name="dto">Product update data</param>
    /// <returns>Success status</returns>
    [HttpPut("{id:int}")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<object>>> UpdateProduct(int id, [FromBody] UpdateProductDto dto)
    {
        try
        {
            if (!IsAdmin())
            {
                return Forbid();
            }

            if (id <= 0)
            {
                return BadRequest(ApiResponse<object>.ErrorResult("Invalid product ID"));
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(ApiResponse<object>.ValidationErrorResult(
                    ModelState.ToDictionary(
                        kvp => kvp.Key,
                        kvp => kvp.Value?.Errors.Select(e => e.ErrorMessage).ToArray() ?? Array.Empty<string>()
                    )));
            }

            await _productService.UpdateProductAsync(id, dto);
            
            _logger.LogInformation("Product {ProductId} updated by admin {UserId}", id, GetCurrentUserId());
            
            return Ok(ApiResponse<object>.SuccessResult(new { message = "Product updated successfully" }));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse<object>.ErrorResult(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating product {ProductId}", id);
            return StatusCode(500, ApiResponse<object>.ErrorResult("An internal error occurred"));
        }
    }

    /// <summary>
    /// Deletes a product and all associated data. Admin only.
    /// </summary>
    /// <param name="id">Product ID</param>
    /// <returns>Success status</returns>
    [HttpDelete("{id:int}")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<object>>> DeleteProduct(int id)
    {
        try
        {
            if (!IsAdmin())
            {
                return Forbid();
            }

            if (id <= 0)
            {
                return BadRequest(ApiResponse<object>.ErrorResult("Invalid product ID"));
            }

            await _productService.DeleteProductAsync(id);
            
            _logger.LogInformation("Product {ProductId} deleted by admin {UserId}", id, GetCurrentUserId());
            
            return Ok(ApiResponse<object>.SuccessResult(new { message = "Product deleted successfully" }));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse<object>.ErrorResult(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting product {ProductId}", id);
            return StatusCode(500, ApiResponse<object>.ErrorResult("An internal error occurred"));
        }
    }

    /// <summary>
    /// Creates a new variant for an existing product. Admin only.
    /// </summary>
    /// <param name="productId">Product ID</param>
    /// <param name="dto">Variant creation data</param>
    /// <returns>Created variant ID</returns>
    [HttpPost("{productId:int}/variants")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<int>>> CreateVariant(int productId, [FromBody] CreateVariantDto dto)
    {
        try
        {
            if (!IsAdmin())
            {
                return Forbid();
            }

            if (productId <= 0)
            {
                return BadRequest(ApiResponse<int>.ErrorResult("Invalid product ID"));
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(ApiResponse<int>.ValidationErrorResult(
                    ModelState.ToDictionary(
                        kvp => kvp.Key,
                        kvp => kvp.Value?.Errors.Select(e => e.ErrorMessage).ToArray() ?? Array.Empty<string>()
                    )));
            }

            var variantId = await _productService.CreateVariantAsync(productId, dto);
            
            _logger.LogInformation("Variant created by admin {UserId} for product {ProductId}: {VariantId}", 
                GetCurrentUserId(), productId, variantId);
            
            return CreatedAtAction(nameof(GetVariant), new { id = productId, variantId }, 
                ApiResponse<int>.SuccessResult(variantId));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse<int>.ErrorResult(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating variant for product {ProductId}", productId);
            return StatusCode(500, ApiResponse<int>.ErrorResult("An internal error occurred"));
        }
    }

    /// <summary>
    /// Updates an existing variant. Admin only.
    /// </summary>
    /// <param name="id">Product ID</param>
    /// <param name="variantId">Variant ID</param>
    /// <param name="dto">Variant update data</param>
    /// <returns>Success status</returns>
    [HttpPut("{id:int}/variants/{variantId:int}")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<object>>> UpdateVariant(int id, int variantId, [FromBody] UpdateVariantDto dto)
    {
        try
        {
            if (!IsAdmin())
            {
                return Forbid();
            }

            if (id <= 0)
            {
                return BadRequest(ApiResponse<object>.ErrorResult("Invalid product ID"));
            }
            
            if (variantId <= 0)
            {
                return BadRequest(ApiResponse<object>.ErrorResult("Invalid variant ID"));
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(ApiResponse<object>.ValidationErrorResult(
                    ModelState.ToDictionary(
                        kvp => kvp.Key,
                        kvp => kvp.Value?.Errors.Select(e => e.ErrorMessage).ToArray() ?? Array.Empty<string>()
                    )));
            }

            // Verify the variant belongs to the specified product
            var variant = await _productService.GetVariantAsync(variantId);
            if (variant == null || variant.ProductId != id)
            {
                return NotFound(ApiResponse<object>.ErrorResult("Variant not found in this product"));
            }

            await _productService.UpdateVariantAsync(variantId, dto);
            
            _logger.LogInformation("Variant {VariantId} updated by admin {UserId}", variantId, GetCurrentUserId());
            
            return Ok(ApiResponse<object>.SuccessResult(new { message = "Variant updated successfully" }));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse<object>.ErrorResult(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating variant {VariantId}", variantId);
            return StatusCode(500, ApiResponse<object>.ErrorResult("An internal error occurred"));
        }
    }

    /// <summary>
    /// Deletes a variant. Admin only.
    /// </summary>
    /// <param name="id">Product ID</param>
    /// <param name="variantId">Variant ID</param>
    /// <returns>Success status</returns>
    [HttpDelete("{id:int}/variants/{variantId:int}")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<object>>> DeleteVariant(int id, int variantId)
    {
        try
        {
            if (!IsAdmin())
            {
                return Forbid();
            }

            if (id <= 0)
            {
                return BadRequest(ApiResponse<object>.ErrorResult("Invalid product ID"));
            }
            
            if (variantId <= 0)
            {
                return BadRequest(ApiResponse<object>.ErrorResult("Invalid variant ID"));
            }

            // Verify the variant belongs to the specified product
            var variant = await _productService.GetVariantAsync(variantId);
            if (variant == null || variant.ProductId != id)
            {
                return NotFound(ApiResponse<object>.ErrorResult("Variant not found in this product"));
            }

            await _productService.DeleteVariantAsync(variantId);
            
            _logger.LogInformation("Variant {VariantId} deleted by admin {UserId}", variantId, GetCurrentUserId());
            
            return Ok(ApiResponse<object>.SuccessResult(new { message = "Variant deleted successfully" }));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse<object>.ErrorResult(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting variant {VariantId}", variantId);
            return StatusCode(500, ApiResponse<object>.ErrorResult("An internal error occurred"));
        }
    }

    /// <summary>
    /// Adjusts stock level for a variant. Admin only.
    /// </summary>
    /// <param name="id">Product ID</param>
    /// <param name="variantId">Variant ID</param>
    /// <param name="dto">Stock adjustment data</param>
    /// <returns>Success status</returns>
    [HttpPost("{id:int}/variants/{variantId:int}/adjust-stock")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<object>>> AdjustStock(int id, int variantId, [FromBody] StockAdjustmentDto dto)
    {
        try
        {
            if (!IsAdmin())
            {
                return Forbid();
            }

            if (id <= 0)
            {
                return BadRequest(ApiResponse<object>.ErrorResult("Invalid product ID"));
            }
            
            if (variantId <= 0)
            {
                return BadRequest(ApiResponse<object>.ErrorResult("Invalid variant ID"));
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(ApiResponse<object>.ValidationErrorResult(
                    ModelState.ToDictionary(
                        kvp => kvp.Key,
                        kvp => kvp.Value?.Errors.Select(e => e.ErrorMessage).ToArray() ?? Array.Empty<string>()
                    )));
            }

            // Verify the variant belongs to the specified product
            var variant = await _productService.GetVariantAsync(variantId);
            if (variant == null || variant.ProductId != id)
            {
                return NotFound(ApiResponse<object>.ErrorResult("Variant not found in this product"));
            }

            // Override the VariantId from the route
            dto.VariantId = variantId;

            var success = await _productService.AdjustVariantStockAsync(variantId, dto.Adjustment, dto.Reason);
            
            if (!success)
            {
                return BadRequest(ApiResponse<object>.ErrorResult("Failed to adjust stock"));
            }

            _logger.LogInformation("Stock adjusted for variant {VariantId} by {Adjustment} by admin {UserId}. Reason: {Reason}", 
                variantId, dto.Adjustment, GetCurrentUserId(), dto.Reason);
            
            return Ok(ApiResponse<object>.SuccessResult(new { message = "Stock adjusted successfully" }));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse<object>.ErrorResult(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error adjusting stock for variant {VariantId}", variantId);
            return StatusCode(500, ApiResponse<object>.ErrorResult("An internal error occurred"));
        }
    }

    /// <summary>
    /// Gets low stock alerts for variants below the specified threshold. Admin only.
    /// </summary>
    /// <param name="threshold">Stock threshold (default: 10)</param>
    /// <returns>List of low stock alerts</returns>
    [HttpGet("low-stock")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<IEnumerable<LowStockAlertDto>>>> GetLowStockAlerts([FromQuery] int threshold = 10)
    {
        try
        {
            if (!IsAdmin())
            {
                return Forbid();
            }

            if (threshold < 0)
            {
                return BadRequest(ApiResponse<IEnumerable<LowStockAlertDto>>.ErrorResult("Threshold must be non-negative"));
            }

            var alerts = await _productService.GetLowStockAlertsAsync(threshold);
            
            return Ok(ApiResponse<IEnumerable<LowStockAlertDto>>.SuccessResult(alerts));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving low stock alerts");
            return StatusCode(500, ApiResponse<IEnumerable<LowStockAlertDto>>.ErrorResult("An internal error occurred"));
        }
    }

    /// <summary>
    /// Uploads an image for a product. Admin only.
    /// </summary>
    /// <param name="productId">Product ID</param>
    /// <param name="file">Image file</param>
    /// <param name="variantId">Optional variant ID</param>
    /// <param name="altText">Alt text for the image</param>
    /// <param name="isPrimary">Whether this is the primary image</param>
    /// <param name="sortOrder">Sort order for the image</param>
    /// <returns>Created image ID</returns>
    [HttpPost("{productId:int}/images")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<int>>> UploadImage(
        int productId,
        IFormFile file,
        [FromForm] int? variantId = null,
        [FromForm] string altText = "",
        [FromForm] bool isPrimary = false,
        [FromForm] int sortOrder = 0)
    {
        try
        {
            if (!IsAdmin())
            {
                return Forbid();
            }

            if (productId <= 0)
            {
                return BadRequest(ApiResponse<int>.ErrorResult("Invalid product ID"));
            }

            if (file == null || file.Length == 0)
            {
                return BadRequest(ApiResponse<int>.ErrorResult("No file uploaded"));
            }

            // Validate file type
            var allowedTypes = new[] { "image/jpeg", "image/jpg", "image/png", "image/gif", "image/webp" };
            if (!allowedTypes.Contains(file.ContentType.ToLower()))
            {
                return BadRequest(ApiResponse<int>.ErrorResult("Invalid file type. Only JPEG, PNG, GIF, and WebP images are allowed"));
            }

            // Validate file size (5MB max)
            if (file.Length > 5 * 1024 * 1024)
            {
                return BadRequest(ApiResponse<int>.ErrorResult("File size must be less than 5MB"));
            }

            var dto = new ImageUploadDto
            {
                ProductId = productId,
                VariantId = variantId,
                AltText = altText,
                IsPrimary = isPrimary,
                SortOrder = sortOrder
            };

            using var stream = file.OpenReadStream();
            var imageId = await _productService.UploadProductImageAsync(productId, dto, stream, file.FileName, file.ContentType);
            
            _logger.LogInformation("Image uploaded by admin {UserId} for product {ProductId}: {ImageId}", 
                GetCurrentUserId(), productId, imageId);
            
            return CreatedAtAction(nameof(GetProduct), new { id = productId }, 
                ApiResponse<int>.SuccessResult(imageId));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse<int>.ErrorResult(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading image for product {ProductId}", productId);
            return StatusCode(500, ApiResponse<int>.ErrorResult("An internal error occurred"));
        }
    }

    /// <summary>
    /// Updates image metadata. Admin only.
    /// </summary>
    /// <param name="imageId">Image ID</param>
    /// <param name="dto">Image update data</param>
    /// <returns>Success status</returns>
    [HttpPut("images/{imageId:int}")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<object>>> UpdateImage(int imageId, [FromBody] ImageUploadDto dto)
    {
        try
        {
            if (!IsAdmin())
            {
                return Forbid();
            }

            if (imageId <= 0)
            {
                return BadRequest(ApiResponse<object>.ErrorResult("Invalid image ID"));
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(ApiResponse<object>.ValidationErrorResult(
                    ModelState.ToDictionary(
                        kvp => kvp.Key,
                        kvp => kvp.Value?.Errors.Select(e => e.ErrorMessage).ToArray() ?? Array.Empty<string>()
                    )));
            }

            await _productService.UpdateProductImageAsync(imageId, dto);
            
            _logger.LogInformation("Image {ImageId} updated by admin {UserId}", imageId, GetCurrentUserId());
            
            return Ok(ApiResponse<object>.SuccessResult(new { message = "Image updated successfully" }));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse<object>.ErrorResult(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating image {ImageId}", imageId);
            return StatusCode(500, ApiResponse<object>.ErrorResult("An internal error occurred"));
        }
    }

    /// <summary>
    /// Deletes an image. Admin only.
    /// </summary>
    /// <param name="imageId">Image ID</param>
    /// <returns>Success status</returns>
    [HttpDelete("images/{imageId:int}")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<object>>> DeleteImage(int imageId)
    {
        try
        {
            if (!IsAdmin())
            {
                return Forbid();
            }

            if (imageId <= 0)
            {
                return BadRequest(ApiResponse<object>.ErrorResult("Invalid image ID"));
            }

            await _productService.DeleteProductImageAsync(imageId);
            
            _logger.LogInformation("Image {ImageId} deleted by admin {UserId}", imageId, GetCurrentUserId());
            
            return Ok(ApiResponse<object>.SuccessResult(new { message = "Image deleted successfully" }));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse<object>.ErrorResult(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting image {ImageId}", imageId);
            return StatusCode(500, ApiResponse<object>.ErrorResult("An internal error occurred"));
        }
    }

    // Helper methods
    private bool IsAdmin()
    {
        return User.FindFirst("isAdmin")?.Value == "True";
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst("userId")?.Value;
        return Guid.TryParse(userIdClaim, out var userId) ? userId : Guid.Empty;
    }
}