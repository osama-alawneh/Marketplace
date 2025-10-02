-- Performance Indexes for Marketplace Platform
-- Migration: 002_Indexes.sql

-- Performance indexes for Products
CREATE INDEX IX_Products_Title ON Products(Title);
CREATE INDEX IX_Products_CategoryId ON Products(CategoryId);
CREATE INDEX IX_Products_CreatedAt ON Products(CreatedAt);
-- Composite index for category browsing with sorting
CREATE INDEX IX_Products_CategoryId_CreatedAt ON Products(CategoryId, CreatedAt DESC);

-- Performance indexes for ProductVariants
CREATE INDEX IX_ProductVariants_ProductId ON ProductVariants(ProductId);
-- Note: Sku already has UNIQUE constraint which creates an index
CREATE INDEX IX_ProductVariants_IsActive ON ProductVariants(IsActive);

-- Low stock monitoring index
CREATE INDEX IX_ProductVariants_Stock_IsActive ON ProductVariants(Stock, IsActive) 
WHERE IsActive = 1;

-- Performance indexes for ProductImages
CREATE INDEX IX_ProductImages_ProductId_IsPrimary ON ProductImages(ProductId, IsPrimary);
CREATE INDEX IX_ProductImages_VariantId ON ProductImages(VariantId);
CREATE INDEX IX_ProductImages_SortOrder ON ProductImages(SortOrder);

-- Performance indexes for Orders
CREATE INDEX IX_Orders_UserId ON Orders(UserId);
CREATE INDEX IX_Orders_CreatedAt ON Orders(CreatedAt);
CREATE INDEX IX_Orders_Status ON Orders(Status);
-- Composite index for user order history queries
CREATE INDEX IX_Orders_UserId_CreatedAt ON Orders(UserId, CreatedAt DESC);

-- Performance indexes for OrderItems
CREATE INDEX IX_OrderItems_OrderId ON OrderItems(OrderId);
CREATE INDEX IX_OrderItems_ProductId ON OrderItems(ProductId);
CREATE INDEX IX_OrderItems_VariantId ON OrderItems(VariantId);

-- Performance indexes for Users
-- Note: Email already has UNIQUE constraint which creates an index
CREATE INDEX IX_Users_IsAdmin ON Users(IsAdmin);

-- Performance indexes for RefreshTokens
CREATE INDEX IX_RefreshTokens_UserId ON RefreshTokens(UserId);
-- Note: Token already has UNIQUE constraint which creates an index
-- Composite index for token validation (used in GetRefreshTokenAsync)
CREATE INDEX IX_RefreshTokens_Token_IsRevoked_ExpiresAt ON RefreshTokens(Token, IsRevoked, ExpiresAt);
-- Index for cleanup operations
CREATE INDEX IX_RefreshTokens_ExpiresAt_IsRevoked ON RefreshTokens(ExpiresAt, IsRevoked);