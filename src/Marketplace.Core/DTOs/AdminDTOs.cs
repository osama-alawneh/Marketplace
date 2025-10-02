using System.ComponentModel.DataAnnotations;

namespace Marketplace.Core.DTOs;

// Admin Dashboard Stats DTO
public class AdminDashboardDto
{
    public int TotalUsers { get; set; }
    public int TotalProducts { get; set; }
    public int TotalOrders { get; set; }
    public decimal TotalRevenue { get; set; }
    public int PendingOrders { get; set; }
    public List<LowStockAlertDto> LowStockAlerts { get; set; } = new();
    public List<RecentOrderDto> RecentOrders { get; set; } = new();
}

// Recent Order DTO for dashboard
public class RecentOrderDto
{
    public Guid Id { get; set; }
    public string UserEmail { get; set; } = string.Empty;
    public decimal Total { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

// Admin Order Management DTO
public class AdminOrderDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string UserEmail { get; set; } = string.Empty;
    public string UserDisplayName { get; set; } = string.Empty;
    public decimal Total { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? PaymentIntentId { get; set; }
    public ShippingAddressDto? ShippingAddress { get; set; }
    public List<OrderItemDto> Items { get; set; } = new();
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

// Admin Order Search DTO
public class AdminOrderSearchDto : SearchCriteriaDto
{
    public string? UserEmail { get; set; }
    public string? Status { get; set; }
    public decimal? MinTotal { get; set; }
    public decimal? MaxTotal { get; set; }
    public DateTime? CreatedAfter { get; set; }
    public DateTime? CreatedBefore { get; set; }
}

// Admin Product Management DTO
public class AdminProductDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string ShortDescription { get; set; } = string.Empty;
    public string LongDescription { get; set; } = string.Empty;
    public int? CategoryId { get; set; }
    public string? CategoryName { get; set; }
    public List<AdminVariantDto> Variants { get; set; } = new();
    public List<ProductImageDto> Images { get; set; } = new();
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public int TotalStock { get; set; }
    public int OrderCount { get; set; }
}

// Admin Variant DTO with additional stats
public class AdminVariantDto
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string Sku { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public decimal? CompareAtPrice { get; set; }
    public int Stock { get; set; }
    public Dictionary<string, object> Attributes { get; set; } = new();
    public bool IsActive { get; set; }
    public int OrderCount { get; set; }
    public decimal Revenue { get; set; }
}

// Bulk Stock Update DTO
public class BulkStockUpdateDto
{
    [Required]
    public List<StockAdjustmentDto> Adjustments { get; set; } = new();
    
    [Required, MaxLength(255)]
    public string Reason { get; set; } = string.Empty;
}

// Sales Report DTO
public class SalesReportDto
{
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public decimal TotalRevenue { get; set; }
    public int TotalOrders { get; set; }
    public int TotalItemsSold { get; set; }
    public decimal AverageOrderValue { get; set; }
    public List<TopProductDto> TopProducts { get; set; } = new();
    public List<DailySalesDto> DailySales { get; set; } = new();
}

// Top Product DTO for reports
public class TopProductDto
{
    public int ProductId { get; set; }
    public string ProductTitle { get; set; } = string.Empty;
    public int QuantitySold { get; set; }
    public decimal Revenue { get; set; }
}

// Daily Sales DTO for reports
public class DailySalesDto
{
    public DateTime Date { get; set; }
    public decimal Revenue { get; set; }
    public int OrderCount { get; set; }
}