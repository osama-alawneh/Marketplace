namespace Marketplace.Core.Entities;

public class Order
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public User? User { get; set; }
    public decimal Total { get; set; }
    public OrderStatus Status { get; set; }
    public string? PaymentIntentId { get; set; }
    public string? ShippingAddress { get; set; } // JSON
    public List<OrderItem> Items { get; set; } = new();
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class OrderItem
{
    public int Id { get; set; }
    public Guid OrderId { get; set; }
    public Order? Order { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    public int VariantId { get; set; }
    public ProductVariant? Variant { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TotalPrice { get; set; }
    public string ProductTitle { get; set; } = string.Empty; // Snapshot
    public string VariantSku { get; set; } = string.Empty; // Snapshot
    public string VariantAttributes { get; set; } = string.Empty; // JSON snapshot
}

public enum OrderStatus
{
    Pending,
    Paid,
    Shipped,
    Delivered,
    Cancelled
}