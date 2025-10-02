-- Seed Data for Marketplace Platform
-- Migration: 003_SeedData.sql

-- Insert Categories
INSERT INTO Categories (Name, Description) VALUES
('Electronics', 'Electronic devices and accessories'),
('Clothing', 'Apparel and fashion items'),
('Books', 'Books and educational materials'),
('Home & Garden', 'Home improvement and gardening supplies'),
('Sports & Outdoors', 'Sports equipment and outdoor gear'),
('Health & Beauty', 'Health, wellness, and beauty products');

-- Insert sample admin user (password: Admin123!)
-- Password hash for 'Admin123!' using BCrypt with work factor 12
INSERT INTO Users (Id, Email, PasswordHash, DisplayName, IsAdmin) VALUES
('11111111-1111-1111-1111-111111111111', 'admin@marketplace.com', '$2a$12$EixZaYVK1fsbw1ZfbX3OXePaWxn96p36WQoeG6Lruj3vjPGga31lW', 'System Administrator', 1);

-- Insert sample regular user (password: User123!)
-- Password hash for 'User123!' using BCrypt with work factor 12
INSERT INTO Users (Id, Email, PasswordHash, DisplayName, IsAdmin) VALUES
('22222222-2222-2222-2222-222222222222', 'user@example.com', '$2a$12$Yy7IJIaLHF5dkIvl.xizP.6oCv0pZ8cJp.B1liZpNcGNlgZaKzQHS', 'John Doe', 0);

GO

-- Declare variables for categories and products
DECLARE @ElectronicsId INT = (SELECT Id FROM Categories WHERE Name = 'Electronics');
DECLARE @ClothingId INT = (SELECT Id FROM Categories WHERE Name = 'Clothing');
DECLARE @BooksId INT = (SELECT Id FROM Categories WHERE Name = 'Books');

-- Insert sample products
-- Electronics Products
INSERT INTO Products (Title, ShortDescription, LongDescription, CategoryId) VALUES
('Wireless Bluetooth Headphones', 'High-quality wireless headphones with noise cancellation', 'Premium wireless Bluetooth headphones featuring active noise cancellation, 30-hour battery life, and superior sound quality. Perfect for music lovers and professionals.', @ElectronicsId),
('Smartphone Case', 'Protective case for smartphones', 'Durable protective case with shock absorption and wireless charging compatibility. Available in multiple colors and sizes.', @ElectronicsId),
('USB-C Cable', 'Fast charging USB-C cable', 'High-speed USB-C cable supporting fast charging and data transfer. Durable braided design with reinforced connectors.', @ElectronicsId);

-- Clothing Products
INSERT INTO Products (Title, ShortDescription, LongDescription, CategoryId) VALUES
('Cotton T-Shirt', 'Comfortable 100% cotton t-shirt', 'Premium quality 100% cotton t-shirt with a comfortable fit. Pre-shrunk fabric ensures lasting size and shape. Available in various colors and sizes.', @ClothingId),
('Denim Jeans', 'Classic fit denim jeans', 'Timeless denim jeans with classic fit and premium denim fabric. Features traditional five-pocket styling and durable construction.', @ClothingId);

-- Books Products
INSERT INTO Products (Title, ShortDescription, LongDescription, CategoryId) VALUES
('Programming Guide', 'Complete guide to modern programming', 'Comprehensive programming guide covering modern development practices, design patterns, and best practices. Perfect for beginners and experienced developers.', @BooksId);

GO

-- Get product IDs for variants (declare after products are inserted)
DECLARE @HeadphonesId INT = (SELECT Id FROM Products WHERE Title = 'Wireless Bluetooth Headphones');
DECLARE @CaseId INT = (SELECT Id FROM Products WHERE Title = 'Smartphone Case');
DECLARE @CableId INT = (SELECT Id FROM Products WHERE Title = 'USB-C Cable');
DECLARE @TShirtId INT = (SELECT Id FROM Products WHERE Title = 'Cotton T-Shirt');
DECLARE @JeansId INT = (SELECT Id FROM Products WHERE Title = 'Denim Jeans');
DECLARE @BookId INT = (SELECT Id FROM Products WHERE Title = 'Programming Guide');

-- Insert Product Variants
-- Headphones variants
INSERT INTO ProductVariants (ProductId, Sku, Price, CompareAtPrice, Stock, Attributes) VALUES
(@HeadphonesId, 'WBH-BLACK-001', 199.99, 249.99, 50, '{"color": "Black", "model": "Premium"}'),
(@HeadphonesId, 'WBH-WHITE-001', 199.99, 249.99, 30, '{"color": "White", "model": "Premium"}'),
(@HeadphonesId, 'WBH-BLUE-001', 199.99, 249.99, 25, '{"color": "Blue", "model": "Premium"}');

-- Smartphone case variants
INSERT INTO ProductVariants (ProductId, Sku, Price, Stock, Attributes) VALUES
(@CaseId, 'SC-CLEAR-IP14', 29.99, 100, '{"color": "Clear", "compatibility": "iPhone 14"}'),
(@CaseId, 'SC-BLACK-IP14', 29.99, 80, '{"color": "Black", "compatibility": "iPhone 14"}'),
(@CaseId, 'SC-CLEAR-IP15', 34.99, 75, '{"color": "Clear", "compatibility": "iPhone 15"}'),
(@CaseId, 'SC-BLACK-IP15', 34.99, 60, '{"color": "Black", "compatibility": "iPhone 15"}');

-- USB-C Cable variants
INSERT INTO ProductVariants (ProductId, Sku, Price, Stock, Attributes) VALUES
(@CableId, 'USBC-1M-BLK', 19.99, 200, '{"length": "1m", "color": "Black"}'),
(@CableId, 'USBC-2M-BLK', 24.99, 150, '{"length": "2m", "color": "Black"}'),
(@CableId, 'USBC-1M-WHT', 19.99, 180, '{"length": "1m", "color": "White"}');

-- T-Shirt variants
INSERT INTO ProductVariants (ProductId, Sku, Price, Stock, Attributes) VALUES
(@TShirtId, 'TS-BLK-S', 24.99, 50, '{"color": "Black", "size": "S"}'),
(@TShirtId, 'TS-BLK-M', 24.99, 75, '{"color": "Black", "size": "M"}'),
(@TShirtId, 'TS-BLK-L', 24.99, 60, '{"color": "Black", "size": "L"}'),
(@TShirtId, 'TS-WHT-S', 24.99, 45, '{"color": "White", "size": "S"}'),
(@TShirtId, 'TS-WHT-M', 24.99, 70, '{"color": "White", "size": "M"}'),
(@TShirtId, 'TS-WHT-L', 24.99, 55, '{"color": "White", "size": "L"}'),
(@TShirtId, 'TS-GRY-M', 24.99, 40, '{"color": "Gray", "size": "M"}'),
(@TShirtId, 'TS-GRY-L', 24.99, 35, '{"color": "Gray", "size": "L"}');

-- Jeans variants
INSERT INTO ProductVariants (ProductId, Sku, Price, CompareAtPrice, Stock, Attributes) VALUES
(@JeansId, 'DJ-BLU-30-32', 79.99, 99.99, 25, '{"color": "Blue", "waist": "30", "length": "32"}'),
(@JeansId, 'DJ-BLU-32-32', 79.99, 99.99, 30, '{"color": "Blue", "waist": "32", "length": "32"}'),
(@JeansId, 'DJ-BLU-34-32', 79.99, 99.99, 28, '{"color": "Blue", "waist": "34", "length": "32"}'),
(@JeansId, 'DJ-BLU-32-34', 79.99, 99.99, 20, '{"color": "Blue", "waist": "32", "length": "34"}'),
(@JeansId, 'DJ-BLK-32-32', 84.99, 99.99, 15, '{"color": "Black", "waist": "32", "length": "32"}'),
(@JeansId, 'DJ-BLK-34-32', 84.99, 99.99, 18, '{"color": "Black", "waist": "34", "length": "32"}');

-- Book variants (single variant for physical book)
INSERT INTO ProductVariants (ProductId, Sku, Price, Stock, Attributes) VALUES
(@BookId, 'PG-PHYS-001', 49.99, 100, '{"format": "Physical", "pages": "450"}'),
(@BookId, 'PG-EBOOK-001', 29.99, 999, '{"format": "E-book", "fileType": "PDF"}');

-- Insert sample product images (placeholder URLs)
INSERT INTO ProductImages (ProductId, ImageUrl, AltText, IsPrimary, SortOrder) VALUES
(@HeadphonesId, '/images/products/headphones-black-main.jpg', 'Wireless Bluetooth Headphones - Black', 1, 1),
(@HeadphonesId, '/images/products/headphones-side-view.jpg', 'Wireless Bluetooth Headphones - Side View', 0, 2),
(@HeadphonesId, '/images/products/headphones-white-main.jpg', 'Wireless Bluetooth Headphones - White', 0, 3),

(@CaseId, '/images/products/case-clear-main.jpg', 'Smartphone Case - Clear', 1, 1),
(@CaseId, '/images/products/case-black-main.jpg', 'Smartphone Case - Black', 0, 2),

(@CableId, '/images/products/usbc-cable-main.jpg', 'USB-C Cable', 1, 1),

(@TShirtId, '/images/products/tshirt-black-main.jpg', 'Cotton T-Shirt - Black', 1, 1),
(@TShirtId, '/images/products/tshirt-white-main.jpg', 'Cotton T-Shirt - White', 0, 2),
(@TShirtId, '/images/products/tshirt-gray-main.jpg', 'Cotton T-Shirt - Gray', 0, 3),

(@JeansId, '/images/products/jeans-blue-main.jpg', 'Denim Jeans - Blue', 1, 1),
(@JeansId, '/images/products/jeans-black-main.jpg', 'Denim Jeans - Black', 0, 2),

(@BookId, '/images/products/programming-guide-cover.jpg', 'Programming Guide - Book Cover', 1, 1);