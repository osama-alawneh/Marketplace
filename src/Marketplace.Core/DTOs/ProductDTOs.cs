using System.ComponentModel.DataAnnotations;

namespace Marketplace.Core.DTOs;

// Product List DTO for catalog display
public class ProductListDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string ShortDescription { get; set; } = string.Empty;
    public decimal MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public string? PrimaryImageUrl { get; set; }
    public bool InStock { get; set; }
    public string? CategoryName { get; set; }
}

// Product Detail DTO for product page
public class ProductDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string ShortDescription { get; set; } = string.Empty;
    public string LongDescription { get; set; } = string.Empty;
    public int? CategoryId { get; set; }
    public string? CategoryName { get; set; }
    public List<ProductVariantDto> Variants { get; set; } = new();
    public List<ProductImageDto> Images { get; set; } = new();
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

// Product Variant DTO
public class ProductVariantDto
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string Sku { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public decimal? CompareAtPrice { get; set; }
    public int Stock { get; set; }
    public Dictionary<string, object> Attributes { get; set; } = new();
    public bool IsActive { get; set; }
}

// Product Image DTO
public class ProductImageDto
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public int? VariantId { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public string AltText { get; set; } = string.Empty;
    public bool IsPrimary { get; set; }
    public int SortOrder { get; set; }
}

// Create Product DTO
public class CreateProductDto
{
    [Required, MaxLength(255)]
    public string Title { get; set; } = string.Empty;
    
    [MaxLength(512)]
    public string ShortDescription { get; set; } = string.Empty;
    
    public string LongDescription { get; set; } = string.Empty;
    
    public int? CategoryId { get; set; }
    
    public List<CreateVariantDto> Variants { get; set; } = new();
}

// Create Variant DTO
public class CreateVariantDto
{
    [Required, MaxLength(100)]
    public string Sku { get; set; } = string.Empty;
    
    [Required, Range(0.01, double.MaxValue)]
    public decimal Price { get; set; }
    
    [Range(0.01, double.MaxValue)]
    public decimal? CompareAtPrice { get; set; }
    
    [Required, Range(0, int.MaxValue)]
    public int Stock { get; set; }
    
    public Dictionary<string, object> Attributes { get; set; } = new();
    
    public bool IsActive { get; set; } = true;
}

// Update Product DTO
public class UpdateProductDto
{
    [Required, MaxLength(255)]
    public string Title { get; set; } = string.Empty;
    
    [MaxLength(512)]
    public string ShortDescription { get; set; } = string.Empty;
    
    public string LongDescription { get; set; } = string.Empty;
    
    public int? CategoryId { get; set; }
}

// Update Variant DTO
public class UpdateVariantDto
{
    public int Id { get; set; }
    
    [Required, MaxLength(100)]
    public string Sku { get; set; } = string.Empty;
    
    [Required, Range(0.01, double.MaxValue)]
    public decimal Price { get; set; }
    
    [Range(0.01, double.MaxValue)]
    public decimal? CompareAtPrice { get; set; }
    
    [Required, Range(0, int.MaxValue)]
    public int Stock { get; set; }
    
    public Dictionary<string, object> Attributes { get; set; } = new();
    
    public bool IsActive { get; set; } = true;
}

// Product Search DTO
public class ProductSearchDto : SearchCriteriaDto
{
    public string? Query { get; set; }
    public int? CategoryId { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public bool? InStock { get; set; }
}

// Category DTOs
public class CategoryDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

public class CreateCategoryDto
{
    [Required, MaxLength(255)]
    public string Name { get; set; } = string.Empty;
    
    [MaxLength(1000)]
    public string Description { get; set; } = string.Empty;
}

// Image Upload DTO
public class ImageUploadDto
{
    [Required]
    public int ProductId { get; set; }
    
    public int? VariantId { get; set; }
    
    [MaxLength(255)]
    public string AltText { get; set; } = string.Empty;
    
    public bool IsPrimary { get; set; }
    
    public int SortOrder { get; set; }
}