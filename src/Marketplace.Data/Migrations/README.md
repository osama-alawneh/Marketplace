# Database Migrations

This folder contains SQL migration scripts for the Marketplace Platform database.

## Migration Files

1. **001_InitialSchema.sql** - Creates all core tables with proper relationships and constraints
2. **002_Indexes.sql** - Adds performance indexes for optimal query performance
3. **003_SeedData.sql** - Inserts sample categories, users, products, and variants for development

## Running Migrations

### Manual Execution
Execute the scripts in order using SQL Server Management Studio or Azure Data Studio:

1. Connect to your SQL Server instance
2. Create the database: `CREATE DATABASE MarketplaceDB`
3. Use the database: `USE MarketplaceDB`
4. Execute scripts in order: 001 → 002 → 003

### Using SqlCmd (Command Line)
```bash
# Create database
sqlcmd -S "server" -d "master" -Q "CREATE DATABASE MarketplaceDB"

# Run migrations
sqlcmd -S "server" -d "MarketplaceDB" -i "001_InitialSchema.sql"
sqlcmd -S "server" -d "MarketplaceDB" -i "002_Indexes.sql"
sqlcmd -S "server" -d "MarketplaceDB" -i "003_SeedData.sql"
```

### Docker Compose Integration
The migration scripts are designed to work with the Docker Compose setup. The database initialization will be handled automatically when the container starts.

## Sample Data

The seed data includes:
- **Categories**: Electronics, Clothing, Books, Home & Garden, Sports & Outdoors, Health & Beauty
- **Users**: 
  - Admin user: `admin@marketplace.com` (password: `Admin123!`)
  - Regular user: `user@example.com` (password: `User123!`)
- **Products**: Sample products with multiple variants and images
- **Variants**: Different sizes, colors, and configurations for each product

## Schema Overview

### Core Tables
- **Users** - User accounts with authentication
- **Categories** - Product categories
- **Products** - Product catalog
- **ProductVariants** - Product variations (size, color, SKU)
- **ProductImages** - Product and variant images
- **Orders** - Customer orders
- **OrderItems** - Individual items within orders
- **RefreshTokens** - JWT refresh token management

### Key Features
- UNIQUEIDENTIFIER for Users and Orders (distributed system friendly)
- IDENTITY for Products and related entities (simpler relationships)
- JSON attributes for flexible variant properties
- Proper foreign key constraints with cascade deletes
- Performance indexes for common queries
- Audit timestamps (CreatedAt, UpdatedAt)