using Marketplace.Core.Entities;

namespace Marketplace.Core.Interfaces;

public interface IPaymentService
{
    Task<PaymentResult> CreatePaymentIntentAsync(Order order);
    Task<PaymentResult> VerifyWebhookAsync(string payload, string signature);
    Task<PaymentResult> CapturePaymentAsync(string paymentIntentId);
}

public class PaymentResult
{
    public bool Success { get; set; }
    public string PaymentIntentId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;
    public string ErrorMessage { get; set; } = string.Empty;
}