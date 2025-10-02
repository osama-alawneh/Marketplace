using System.ComponentModel.DataAnnotations;

namespace Marketplace.Core.DTOs;

// Payment Result DTO
public class PaymentResultDto
{
    public bool Success { get; set; }
    public string? PaymentIntentId { get; set; }
    public string? ClientSecret { get; set; }
    public string? Error { get; set; }
    public string? Status { get; set; }
    public decimal? Amount { get; set; }
    public string? Currency { get; set; } = "USD";
}

// Payment Intent DTO
public class CreatePaymentIntentDto
{
    [Required]
    public Guid OrderId { get; set; }
    
    [Required, Range(0.01, double.MaxValue)]
    public decimal Amount { get; set; }
    
    [Required]
    public string Currency { get; set; } = "USD";
    
    public Dictionary<string, string> Metadata { get; set; } = new();
}

// Payment Confirmation DTO
public class PaymentConfirmationDto
{
    [Required]
    public string PaymentIntentId { get; set; } = string.Empty;
    
    [Required]
    public Guid OrderId { get; set; }
}

// Webhook Event DTO
public class WebhookEventDto
{
    public string EventType { get; set; } = string.Empty;
    public string PaymentIntentId { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public decimal? Amount { get; set; }
    public string? Currency { get; set; }
    public Dictionary<string, object> Metadata { get; set; } = new();
}

// Refund Request DTO
public class RefundRequestDto
{
    [Required]
    public string PaymentIntentId { get; set; } = string.Empty;
    
    [Required, Range(0.01, double.MaxValue)]
    public decimal Amount { get; set; }
    
    [MaxLength(500)]
    public string? Reason { get; set; }
}

// Refund Result DTO
public class RefundResultDto
{
    public bool Success { get; set; }
    public string? RefundId { get; set; }
    public decimal? Amount { get; set; }
    public string? Status { get; set; }
    public string? Error { get; set; }
}