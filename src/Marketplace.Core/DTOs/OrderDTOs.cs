using System.ComponentModel.DataAnnotations;

namespace Marketplace.Core.DTOs;

// Order DTO for order details
public class OrderDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public decimal Total { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? PaymentIntentId { get; set; }
    public ShippingAddressDto? ShippingAddress { get; set; }
    public List<OrderItemDto> Items { get; set; } = new();
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

// Order List DTO for order history
public class OrderListDto
{
    public Guid Id { get; set; }
    public decimal Total { get; set; }
    public string Status { get; set; } = string.Empty;
    public int ItemCount { get; set; }
    public DateTime CreatedAt { get; set; }
}

// Order Item DTO
public class OrderItemDto
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public int VariantId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TotalPrice { get; set; }
    public string ProductTitle { get; set; } = string.Empty;
    public string VariantSku { get; set; } = string.Empty;
    public Dictionary<string, object> VariantAttributes { get; set; } = new();
    public string? ProductImageUrl { get; set; }
}

// Create Order DTO
public class CreateOrderDto
{
    [Required]
    public List<CreateOrderItemDto> Items { get; set; } = new();
    
    [Required]
    public ShippingAddressDto ShippingAddress { get; set; } = new();
}

// Create Order Item DTO
public class CreateOrderItemDto
{
    [Required]
    public int VariantId { get; set; }
    
    [Required, Range(1, int.MaxValue)]
    public int Quantity { get; set; }
}

// Shipping Address DTO
public class ShippingAddressDto
{
    [Required, MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;
    
    [Required, MaxLength(100)]
    public string LastName { get; set; } = string.Empty;
    
    [Required, MaxLength(255)]
    public string AddressLine1 { get; set; } = string.Empty;
    
    [MaxLength(255)]
    public string? AddressLine2 { get; set; }
    
    [Required, MaxLength(100)]
    public string City { get; set; } = string.Empty;
    
    [Required, MaxLength(100)]
    public string State { get; set; } = string.Empty;
    
    [Required, MaxLength(20)]
    public string PostalCode { get; set; } = string.Empty;
    
    [Required, MaxLength(100)]
    public string Country { get; set; } = string.Empty;
    
    [Phone]
    public string? PhoneNumber { get; set; }
}

// Update Order Status DTO
public class UpdateOrderStatusDto
{
    [Required]
    public string Status { get; set; } = string.Empty;
}

// Cart Item DTO (for frontend cart management)
public class CartItemDto
{
    public int VariantId { get; set; }
    public int Quantity { get; set; }
    public string ProductTitle { get; set; } = string.Empty;
    public string VariantSku { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public Dictionary<string, object> Attributes { get; set; } = new();
    public string? ImageUrl { get; set; }
    public int Stock { get; set; }
}

// Order Summary DTO (for checkout)
public class OrderSummaryDto
{
    public List<CartItemDto> Items { get; set; } = new();
    public decimal Subtotal { get; set; }
    public decimal Tax { get; set; }
    public decimal Shipping { get; set; }
    public decimal Total { get; set; }
}