namespace Marketplace.Core.DTOs;

// Paginated result wrapper
public class PagedResult<T>
{
    public List<T> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
    public bool HasNextPage => Page < TotalPages;
    public bool HasPreviousPage => Page > 1;
}

// API Response wrapper
public class ApiResponse<T>
{
    public bool Success { get; set; }
    public T? Data { get; set; }
    public string? Error { get; set; }
    public Dictionary<string, string[]>? ValidationErrors { get; set; }
    public string? TraceId { get; set; }

    public static ApiResponse<T> SuccessResult(T data)
    {
        return new ApiResponse<T>
        {
            Success = true,
            Data = data
        };
    }

    public static ApiResponse<T> ErrorResult(string error)
    {
        return new ApiResponse<T>
        {
            Success = false,
            Error = error
        };
    }

    public static ApiResponse<T> ValidationErrorResult(Dictionary<string, string[]> validationErrors)
    {
        return new ApiResponse<T>
        {
            Success = false,
            ValidationErrors = validationErrors
        };
    }
}

// File Upload Result DTO
public class FileUploadResultDto
{
    public bool Success { get; set; }
    public string? FileUrl { get; set; }
    public string? Error { get; set; }
    public string? FileName { get; set; }
    public long? FileSize { get; set; }
}

// Stock Adjustment DTO (for admin)
public class StockAdjustmentDto
{
    public int VariantId { get; set; }
    public int Adjustment { get; set; } // Positive for increase, negative for decrease
    public string Reason { get; set; } = string.Empty;
}

// Low Stock Alert DTO
public class LowStockAlertDto
{
    public int VariantId { get; set; }
    public string ProductTitle { get; set; } = string.Empty;
    public string VariantSku { get; set; } = string.Empty;
    public int CurrentStock { get; set; }
    public int Threshold { get; set; }
    public Dictionary<string, object> VariantAttributes { get; set; } = new();
}

// Search Criteria base class
public abstract class SearchCriteriaDto
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string SortBy { get; set; } = "id";
    public string SortOrder { get; set; } = "asc";
    
    public int Skip => (Page - 1) * PageSize;
    public int Take => PageSize;
}