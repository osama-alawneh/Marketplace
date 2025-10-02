# Design Document

## Overview

The marketplace platform follows a clean architecture pattern with clear separation of concerns across multiple layers. The system is designed as a full-stack application with a React/Next.js frontend communicating with a .NET 8 Web API backend through RESTful endpoints. The architecture prioritizes maintainability, testability, and extensibility while keeping the initial implementation simple and focused on core marketplace functionality.

The backend implements a layered architecture: Controllers handle HTTP concerns, Services contain business logic, Repositories manage data access through Dapper, and Infrastructure provides cross-cutting concerns like authentication and file storage. This design allows for easy testing, clear boundaries between concerns, and straightforward extension points for future features.

## Architecture

### System Architecture Diagram

```mermaid
graph TB
    subgraph "Frontend (Next.js)"
        UI[React Components]
        Store[Zustand Store]
        API[API Client]
    end
    
    subgraph "Backend (.NET 8)"
        Controllers[Controllers Layer]
        Services[Services Layer]
        Repos[Repository Layer]
        Infra[Infrastructure Layer]
    end
    
    subgraph "External Services"
        DB[(SQL Server)]
        S3[AWS S3]
        Stripe[Payment Provider]
    end
    
    UI --> Store
    UI --> API
    API --> Controllers
    Controllers --> Services
    Services --> Repos
    Services --> Infra
    Repos --> DB
    Infra --> S3
    Infra --> Stripe
```

### Backend Layer Responsibilities

**Controllers Layer (Marketplace.Api)**
- HTTP request/response handling
- Input validation and model binding
- Authentication/authorization enforcement
- API versioning (/api/v1/ routing with middleware support for future /v2/)
- Error handling and status code management
- Request correlation ID generation and propagation

**Services Layer (Marketplace.Services)**
- Business logic implementation
- Data validation and business rules
- Transaction coordination
- Integration with external services
- Domain-specific operations

**Repository Layer (Marketplace.Data)**
- Data access abstraction
- SQL query execution via Dapper
- Database transaction management
- Entity mapping and hydration
- Migration script management

**Infrastructure Layer (Marketplace.Infrastructure)**
- Cross-cutting concerns (logging, caching)
- Authentication and authorization
- File storage abstraction
- Payment service integration
- Configuration management
- Search result caching (in-memory/Redis for repeated queries)
- Request correlation and distributed tracing

### Frontend Architecture

**Component Structure**
- Page components for routing (Next.js pages)
- Reusable UI components with Tailwind CSS
- Custom hooks for API integration
- Centralized state management with Zustand

**State Management Strategy**
- Client-side cart state with localStorage persistence
- Authentication state in React context with automatic token renewal
- API response caching for product data
- Optimistic updates for better UX

**Frontend Authentication Flow:**
- Store access token in memory (React state/context)
- Automatic refresh token renewal before expiration
- Fallback handling for expired tokens (redirect to login)
- Correlation IDs for frontend-backend request tracing

## Components and Interfaces

### Core Domain Models

```csharp
// Core Entities
public class User
{
    public Guid Id { get; set; }
    public string Email { get; set; }
    public string PasswordHash { get; set; }
    public string DisplayName { get; set; }
    public bool IsAdmin { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class Product
{
    public int Id { get; set; }
    public string Title { get; set; }
    public string ShortDescription { get; set; }
    public string LongDescription { get; set; }
    public int? CategoryId { get; set; }
    public List<ProductVariant> Variants { get; set; }
    public List<ProductImage> Images { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class ProductVariant
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string Sku { get; set; }
    public decimal Price { get; set; }
    public decimal? CompareAtPrice { get; set; }
    public int Stock { get; set; }
    public string Attributes { get; set; } // JSON
    public bool IsActive { get; set; }
}

public class Order
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public decimal Total { get; set; }
    public OrderStatus Status { get; set; }
    public List<OrderItem> Items { get; set; }
    public DateTime CreatedAt { get; set; }
}
```

### Service Interfaces

```csharp
public interface IAuthService
{
    Task<AuthResult> RegisterAsync(RegisterDto dto);
    Task<AuthResult> LoginAsync(LoginDto dto);
    Task<AuthResult> RefreshTokenAsync(string refreshToken);
    Task RevokeTokenAsync(string refreshToken);
}

public interface IProductService
{
    Task<ProductDto> GetProductAsync(int id);
    Task<PagedResult<ProductListDto>> SearchProductsAsync(ProductSearchDto search);
    Task<int> CreateProductAsync(CreateProductDto dto);
    Task UpdateProductAsync(int id, UpdateProductDto dto);
    Task DeleteProductAsync(int id);
}

public interface IOrderService
{
    Task<OrderDto> CreateOrderAsync(CreateOrderDto dto, Guid userId);
    Task<OrderDto> GetOrderAsync(Guid orderId, Guid userId);
    Task<PagedResult<OrderListDto>> GetUserOrdersAsync(Guid userId, int page, int pageSize);
    Task UpdateOrderStatusAsync(Guid orderId, OrderStatus status);
}

public interface IFileStorage
{
    Task<string> UploadFileAsync(Stream fileStream, string fileName, string contentType);
    Task<bool> DeleteFileAsync(string fileUrl);
    Task<Stream> GetFileAsync(string fileUrl);
}

public interface IPaymentService
{
    Task<PaymentResult> CreatePaymentIntentAsync(Order order);
    Task<PaymentResult> VerifyWebhookAsync(string payload, string signature);
    Task<PaymentResult> CapturePaymentAsync(string paymentIntentId);
}

// Mock implementation for MVP
public class MockPaymentService : IPaymentService
{
    public Task<PaymentResult> CreatePaymentIntentAsync(Order order)
    {
        return Task.FromResult(new PaymentResult 
        { 
            Success = true, 
            PaymentIntentId = $"mock_pi_{Guid.NewGuid()}", 
            ClientSecret = "mock_secret_for_frontend" 
        });
    }
    
    public Task<PaymentResult> VerifyWebhookAsync(string payload, string signature)
    {
        return Task.FromResult(new PaymentResult { Success = true });
    }
    
    public Task<PaymentResult> CapturePaymentAsync(string paymentIntentId)
    {
        return Task.FromResult(new PaymentResult { Success = true });
    }
}
```

### Repository Interfaces

```csharp
public interface IProductRepository
{
    Task<Product> GetProductWithVariantsAsync(int id);
    Task<IEnumerable<ProductListItem>> GetProductsAsync(ProductSearchCriteria criteria);
    Task<int> GetProductCountAsync(ProductSearchCriteria criteria);
    Task<int> CreateProductAsync(Product product);
    Task UpdateProductAsync(Product product);
    Task DeleteProductAsync(int id);
    Task<IEnumerable<ProductVariant>> GetLowStockVariantsAsync(int threshold);
}

public interface IOrderRepository
{
    Task<Guid> CreateOrderAsync(Order order);
    Task<Order> GetOrderAsync(Guid orderId);
    Task<IEnumerable<Order>> GetUserOrdersAsync(Guid userId, int skip, int take);
    Task UpdateOrderStatusAsync(Guid orderId, OrderStatus status);
    Task<bool> UpdateVariantStockAsync(int variantId, int quantity);
}

public interface IUserRepository
{
    Task<User> GetUserByEmailAsync(string email);
    Task<User> GetUserByIdAsync(Guid id);
    Task<Guid> CreateUserAsync(User user);
    Task UpdateUserAsync(User user);
}
```

## Data Models

### Database Schema Design

The database schema supports the core marketplace functionality with proper normalization and indexing:

**Key Design Decisions:**
- Use UNIQUEIDENTIFIER for Users and Orders (better for distributed systems)
- Use IDENTITY for Products and related entities (simpler for relationships)
- Store variant attributes as JSON for flexibility
- Separate ProductImages table for multiple images per product/variant
- Decimal(12,2) for monetary values to avoid floating-point issues

**Critical Indexes:**
```sql
-- Performance indexes
CREATE INDEX IX_Products_Title ON Products(Title);
CREATE INDEX IX_Products_CategoryId ON Products(CategoryId);
CREATE INDEX IX_ProductVariants_ProductId ON ProductVariants(ProductId);
CREATE INDEX IX_ProductVariants_Sku ON ProductVariants(Sku);
CREATE INDEX IX_Orders_UserId ON Orders(UserId);
CREATE INDEX IX_Orders_CreatedAt ON Orders(CreatedAt);
CREATE INDEX IX_OrderItems_OrderId ON OrderItems(OrderId);
CREATE INDEX IX_ProductImages_ProductId_IsPrimary ON ProductImages(ProductId, IsPrimary);

-- Low stock monitoring
CREATE INDEX IX_ProductVariants_Stock_IsActive ON ProductVariants(Stock, IsActive) 
WHERE IsActive = 1;
```

### DTO Design Strategy

**Request/Response DTOs:**
- Separate DTOs for Create, Update, and Read operations
- Include validation attributes on request DTOs
- Flatten complex relationships in response DTOs for frontend consumption
- Use AutoMapper or manual mapping for entity-DTO conversion

**Example DTOs:**
```csharp
public class CreateProductDto
{
    [Required, MaxLength(255)]
    public string Title { get; set; }
    
    [MaxLength(512)]
    public string ShortDescription { get; set; }
    
    public string LongDescription { get; set; }
    
    public int? CategoryId { get; set; }
    
    public List<CreateVariantDto> Variants { get; set; }
}

public class ProductListDto
{
    public int Id { get; set; }
    public string Title { get; set; }
    public string ShortDescription { get; set; }
    public decimal MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public string PrimaryImageUrl { get; set; }
    public bool InStock { get; set; }
}
```

## Error Handling

### Global Exception Handling Strategy

**Exception Middleware:**
- Catch all unhandled exceptions at the middleware level
- Log exceptions with correlation IDs for tracing
- Return consistent error response format
- Hide sensitive information in production

**Custom Exception Types:**
```csharp
public class BusinessException : Exception
{
    public string ErrorCode { get; }
    public BusinessException(string errorCode, string message) : base(message)
    {
        ErrorCode = errorCode;
    }
}

public class ValidationException : Exception
{
    public Dictionary<string, string[]> Errors { get; }
    public ValidationException(Dictionary<string, string[]> errors) : base("Validation failed")
    {
        Errors = errors;
    }
}
```

**Error Response Format:**
```json
{
    "success": false,
    "error": {
        "code": "INSUFFICIENT_STOCK",
        "message": "Not enough stock available for this item",
        "details": {
            "variantId": 123,
            "requested": 5,
            "available": 2
        }
    },
    "traceId": "correlation-id-here"
}
```

### Stock Management Error Handling

**Concurrency Control:**
- Use database-level atomic updates for stock changes
- Implement optimistic concurrency for order processing
- Handle race conditions gracefully with appropriate error messages
- Provide clear feedback when items become unavailable during checkout

## Testing Strategy

### Unit Testing Approach

**Services Layer Testing:**
- Mock repository dependencies using Moq
- Test business logic in isolation
- Cover edge cases and validation scenarios
- Use xUnit with FluentAssertions for readable tests

**Repository Testing:**
- Use in-memory database or test containers
- Test SQL queries and data mapping
- Verify transaction handling
- Test concurrent access scenarios

**Controller Testing:**
- Mock service dependencies
- Test HTTP-specific concerns (routing, model binding)
- Verify authentication/authorization
- Test error response formatting

### Integration Testing Strategy

**Database Integration Tests:**
- Use Docker containers for SQL Server
- Test complete data access workflows
- Verify migration scripts
- Test performance under load

**API Integration Tests:**
- Test complete request/response cycles
- Verify authentication flows
- Test file upload functionality
- Validate API contract compliance

### Frontend Testing Approach

**Component Testing:**
- Use React Testing Library for component behavior
- Test user interactions and state changes
- Mock API calls with MSW (Mock Service Worker)
- Test responsive design and accessibility

**E2E Testing:**
- Use Playwright for critical user journeys
- Test complete purchase workflows
- Verify cross-browser compatibility
- Test mobile responsiveness

## Security Considerations

### Authentication Security

**JWT Implementation:**
- Short-lived access tokens (15 minutes)
- Rotating refresh tokens stored securely
- HttpOnly, Secure, SameSite cookies for refresh tokens
- Token blacklisting capability for logout

**Password Security:**
- BCrypt with appropriate work factor (12+ rounds)
- Password strength validation
- Rate limiting on authentication endpoints
- Account lockout after failed attempts

### Data Protection

**Input Validation:**
- Server-side validation for all inputs
- SQL injection prevention through parameterized queries
- File upload validation (type, size, content scanning)
- HTML sanitization for user-generated content

**Authorization:**
- Role-based access control (RBAC)
- Resource-based authorization for user-specific data
- Admin endpoint protection
- API rate limiting and throttling

### Infrastructure Security

**Configuration Management:**
- Environment-based configuration
- Secrets management (Azure Key Vault, AWS Secrets Manager)
- Secure connection strings
- HTTPS enforcement

**Monitoring and Logging:**
- Security event logging
- Failed authentication tracking
- Suspicious activity detection
- Audit trails for admin actions
- Correlation ID tracking between frontend and backend
- Structured logging with request/response context
- Performance monitoring for search queries and database operations