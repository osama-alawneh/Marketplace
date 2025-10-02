using Dapper;
using Marketplace.Core.DTOs;
using Marketplace.Core.Entities;
using Marketplace.Core.Interfaces;
using System.Data;
using System.Text;
using System.Text.Json;

namespace Marketplace.Data.Repositories;

public class ProductRepository : IProductRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public ProductRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<Product?> GetProductWithVariantsAsync(int id)
    {
        using var connection = _connectionFactory.CreateConnection();
        
        const string sql = @"
            SELECT 
                p.Id, p.Title, p.ShortDescription, p.LongDescription, 
                p.CategoryId, p.CreatedAt, p.UpdatedAt,
                c.Id, c.Name, c.Description, c.CreatedAt, c.UpdatedAt,
                v.Id, v.ProductId, v.Sku, v.Price, v.CompareAtPrice, 
                v.Stock, v.Attributes, v.IsActive, v.CreatedAt, v.UpdatedAt,
                i.Id, i.ProductId, i.VariantId, i.ImageUrl, i.AltText, 
                i.IsPrimary, i.SortOrder, i.CreatedAt
            FROM Products p
            LEFT JOIN Categories c ON p.CategoryId = c.Id
            LEFT JOIN ProductVariants v ON p.Id = v.ProductId AND v.IsActive = 1
            LEFT JOIN ProductImages i ON p.Id = i.ProductId
            WHERE p.Id = @Id
            ORDER BY v.Id, i.SortOrder, i.Id";

        var productDict = new Dictionary<int, Product>();
        var variantDict = new Dictionary<int, ProductVariant>();

        await connection.QueryAsync<Product, Category, ProductVariant, ProductImage, Product>(
            sql,
            (product, category, variant, image) =>
            {
                if (!productDict.TryGetValue(product.Id, out var existingProduct))
                {
                    product.Category = category;
                    product.Variants = new List<ProductVariant>();
                    product.Images = new List<ProductImage>();
                    productDict[product.Id] = product;
                    existingProduct = product;
                }

                if (variant != null && !variantDict.ContainsKey(variant.Id))
                {
                    variantDict[variant.Id] = variant;
                    existingProduct.Variants.Add(variant);
                }

                if (image != null && !existingProduct.Images.Any(i => i.Id == image.Id))
                {
                    existingProduct.Images.Add(image);
                }

                return existingProduct;
            },
            new { Id = id },
            splitOn: "Id,Id,Id");

        return productDict.Values.FirstOrDefault();
    }

    public async Task<PagedResult<ProductListDto>> GetProductsAsync(ProductSearchDto searchCriteria)
    {
        using var connection = _connectionFactory.CreateConnection();
        
        var builder = new SqlBuilder();
        var parameters = new DynamicParameters();
        
        // Build WHERE conditions using SqlBuilder
        if (!string.IsNullOrWhiteSpace(searchCriteria.Query))
        {
            builder.Where("(p.Title LIKE @Query OR p.ShortDescription LIKE @Query)");
            parameters.Add("Query", $"%{searchCriteria.Query}%");
        }
        
        if (searchCriteria.CategoryId.HasValue)
        {
            builder.Where("p.CategoryId = @CategoryId");
            parameters.Add("CategoryId", searchCriteria.CategoryId.Value);
        }
        
        if (searchCriteria.InStock.HasValue && searchCriteria.InStock.Value)
        {
            builder.Where("EXISTS (SELECT 1 FROM ProductVariants pv WHERE pv.ProductId = p.Id AND pv.Stock > 0 AND pv.IsActive = 1)");
        }
        
        if (searchCriteria.MinPrice.HasValue)
        {
            builder.Where("EXISTS(SELECT 1 FROM ProductVariants pv3 WHERE pv3.ProductId = p.Id AND pv3.Price >= @MinPrice AND pv3.IsActive = 1)");
            parameters.Add("MinPrice", searchCriteria.MinPrice.Value);
        }
        
        if (searchCriteria.MaxPrice.HasValue)
        {
            builder.Where("EXISTS(SELECT 1 FROM ProductVariants pv4 WHERE pv4.ProductId = p.Id AND pv4.Price <= @MaxPrice AND pv4.IsActive = 1)");
            parameters.Add("MaxPrice", searchCriteria.MaxPrice.Value);
        }
        
        // Build ORDER BY clause using SqlBuilder
        var orderByClause = GetOrderByClause(searchCriteria.SortBy, searchCriteria.SortOrder);
        builder.OrderBy(orderByClause.Replace("ORDER BY ", ""));
        
        // Count query template
        var countTemplate = builder.AddTemplate(@"
            SELECT COUNT(DISTINCT p.Id)
            FROM Products p
            LEFT JOIN Categories c ON p.CategoryId = c.Id
            LEFT JOIN ProductVariants pv ON p.Id = pv.ProductId AND pv.IsActive = 1
            /**where**/");
        
        var totalCount = await connection.QuerySingleAsync<int>(countTemplate.RawSql, parameters);
        
        // Main query template
        var queryTemplate = builder.AddTemplate(@"
            SELECT DISTINCT
                p.Id, 
                p.Title, 
                p.ShortDescription, 
                p.CategoryId,
                c.Name as CategoryName,
                ISNULL((SELECT MIN(pv2.Price) FROM ProductVariants pv2 WHERE pv2.ProductId = p.Id AND pv2.IsActive = 1), 0) as MinPrice,
                ISNULL((SELECT MAX(pv2.Price) FROM ProductVariants pv2 WHERE pv2.ProductId = p.Id AND pv2.IsActive = 1), 0) as MaxPrice,
                CASE WHEN EXISTS(SELECT 1 FROM ProductVariants pv2 WHERE pv2.ProductId = p.Id AND pv2.Stock > 0 AND pv2.IsActive = 1) THEN 1 ELSE 0 END as InStock,
                (SELECT TOP 1 pi.ImageUrl FROM ProductImages pi WHERE pi.ProductId = p.Id AND pi.IsPrimary = 1) as PrimaryImageUrl
            FROM Products p
            LEFT JOIN Categories c ON p.CategoryId = c.Id
            LEFT JOIN ProductVariants pv ON p.Id = pv.ProductId AND pv.IsActive = 1
            /**where**/
            /**orderby**/
            OFFSET @Skip ROWS
            FETCH NEXT @Take ROWS ONLY");
        
        parameters.Add("Skip", searchCriteria.Skip);
        parameters.Add("Take", searchCriteria.Take);
        
        var products = await connection.QueryAsync<ProductListDto>(queryTemplate.RawSql, parameters);
        
        return new PagedResult<ProductListDto>
        {
            Items = products.ToList(),
            TotalCount = totalCount,
            Page = searchCriteria.Page,
            PageSize = searchCriteria.PageSize
        };
    }

    public async Task<int> GetProductCountAsync(ProductSearchDto searchCriteria)
    {
        using var connection = _connectionFactory.CreateConnection();
        
        var builder = new SqlBuilder();
        var parameters = new DynamicParameters();
        
        // Build WHERE conditions using SqlBuilder
        if (!string.IsNullOrWhiteSpace(searchCriteria.Query))
        {
            builder.Where("(p.Title LIKE @Query OR p.ShortDescription LIKE @Query)");
            parameters.Add("Query", $"%{searchCriteria.Query}%");
        }
        
        if (searchCriteria.CategoryId.HasValue)
        {
            builder.Where("p.CategoryId = @CategoryId");
            parameters.Add("CategoryId", searchCriteria.CategoryId.Value);
        }
        
        if (searchCriteria.InStock.HasValue && searchCriteria.InStock.Value)
        {
            builder.Where("EXISTS (SELECT 1 FROM ProductVariants pv WHERE pv.ProductId = p.Id AND pv.Stock > 0 AND pv.IsActive = 1)");
        }
        
        if (searchCriteria.MinPrice.HasValue)
        {
            builder.Where("EXISTS(SELECT 1 FROM ProductVariants pv3 WHERE pv3.ProductId = p.Id AND pv3.Price >= @MinPrice AND pv3.IsActive = 1)");
            parameters.Add("MinPrice", searchCriteria.MinPrice.Value);
        }
        
        if (searchCriteria.MaxPrice.HasValue)
        {
            builder.Where("EXISTS(SELECT 1 FROM ProductVariants pv4 WHERE pv4.ProductId = p.Id AND pv4.Price <= @MaxPrice AND pv4.IsActive = 1)");
            parameters.Add("MaxPrice", searchCriteria.MaxPrice.Value);
        }

        var template = builder.AddTemplate(@"
            SELECT COUNT(DISTINCT p.Id)
            FROM Products p
            LEFT JOIN Categories c ON p.CategoryId = c.Id
            /**where**/");
        
        return await connection.QuerySingleAsync<int>(template.RawSql, parameters);
    }

    public async Task<int> CreateProductAsync(Product product)
    {
        using var connection = _connectionFactory.CreateConnection();
        using var transaction = connection.BeginTransaction();
        
        try
        {
            const string sql = @"
                INSERT INTO Products (Title, ShortDescription, LongDescription, CategoryId, CreatedAt)
                VALUES (@Title, @ShortDescription, @LongDescription, @CategoryId, @CreatedAt);
                SELECT CAST(SCOPE_IDENTITY() as int);";

            product.CreatedAt = DateTime.UtcNow;
            var productId = await connection.QuerySingleAsync<int>(sql, product, transaction);
            
            // Create variants if any
            foreach (var variant in product.Variants)
            {
                variant.ProductId = productId;
                await CreateVariantInternalAsync(connection, transaction, variant);
            }
            
            // Create images if any
            foreach (var image in product.Images)
            {
                image.ProductId = productId;
                await CreateProductImageInternalAsync(connection, transaction, image);
            }
            
            transaction.Commit();
            return productId;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public async Task UpdateProductAsync(Product product)
    {
        using var connection = _connectionFactory.CreateConnection();
        
        const string sql = @"
            UPDATE Products 
            SET Title = @Title, 
                ShortDescription = @ShortDescription, 
                LongDescription = @LongDescription, 
                CategoryId = @CategoryId, 
                UpdatedAt = @UpdatedAt
            WHERE Id = @Id";

        product.UpdatedAt = DateTime.UtcNow;
        await connection.ExecuteAsync(sql, product);
    }

    public async Task DeleteProductAsync(int id)
    {
        using var connection = _connectionFactory.CreateConnection();
        using var transaction = connection.BeginTransaction();
        
        try
        {
            // Delete images first
            await connection.ExecuteAsync("DELETE FROM ProductImages WHERE ProductId = @Id", new { Id = id }, transaction);
            
            // Delete variants
            await connection.ExecuteAsync("DELETE FROM ProductVariants WHERE ProductId = @Id", new { Id = id }, transaction);
            
            // Delete product
            await connection.ExecuteAsync("DELETE FROM Products WHERE Id = @Id", new { Id = id }, transaction);
            
            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public async Task<ProductVariant?> GetVariantAsync(int variantId)
    {
        using var connection = _connectionFactory.CreateConnection();
        
        const string sql = @"
            SELECT Id, ProductId, Sku, Price, CompareAtPrice, Stock, Attributes, IsActive, CreatedAt, UpdatedAt
            FROM ProductVariants 
            WHERE Id = @Id";

        return await connection.QueryFirstOrDefaultAsync<ProductVariant>(sql, new { Id = variantId });
    }

    public async Task<int> CreateVariantAsync(ProductVariant variant)
    {
        using var connection = _connectionFactory.CreateConnection();
        return await CreateVariantInternalAsync(connection, null, variant);
    }

    private async Task<int> CreateVariantInternalAsync(IDbConnection connection, IDbTransaction? transaction, ProductVariant variant)
    {
        const string sql = @"
            INSERT INTO ProductVariants (ProductId, Sku, Price, CompareAtPrice, Stock, Attributes, IsActive, CreatedAt)
            VALUES (@ProductId, @Sku, @Price, @CompareAtPrice, @Stock, @Attributes, @IsActive, @CreatedAt);
            SELECT CAST(SCOPE_IDENTITY() as int);";

        variant.CreatedAt = DateTime.UtcNow;
        return await connection.QuerySingleAsync<int>(sql, variant, transaction);
    }

    public async Task UpdateVariantAsync(ProductVariant variant)
    {
        using var connection = _connectionFactory.CreateConnection();
        
        const string sql = @"
            UPDATE ProductVariants 
            SET Sku = @Sku, 
                Price = @Price, 
                CompareAtPrice = @CompareAtPrice, 
                Stock = @Stock, 
                Attributes = @Attributes, 
                IsActive = @IsActive, 
                UpdatedAt = @UpdatedAt
            WHERE Id = @Id";

        variant.UpdatedAt = DateTime.UtcNow;
        await connection.ExecuteAsync(sql, variant);
    }

    public async Task DeleteVariantAsync(int variantId)
    {
        using var connection = _connectionFactory.CreateConnection();
        
        const string sql = "DELETE FROM ProductVariants WHERE Id = @Id";
        await connection.ExecuteAsync(sql, new { Id = variantId });
    }

    public async Task<bool> UpdateVariantStockAsync(int variantId, int newStock)
    {
        using var connection = _connectionFactory.CreateConnection();
        
        const string sql = @"
            UPDATE ProductVariants 
            SET Stock = @Stock, UpdatedAt = @UpdatedAt
            WHERE Id = @Id AND IsActive = 1";

        var rowsAffected = await connection.ExecuteAsync(sql, new 
        { 
            Id = variantId, 
            Stock = newStock, 
            UpdatedAt = DateTime.UtcNow 
        });
        
        return rowsAffected > 0;
    }

    public async Task<IEnumerable<ProductVariant>> GetLowStockVariantsAsync(int threshold = 10)
    {
        using var connection = _connectionFactory.CreateConnection();
        
        const string sql = @"
            SELECT pv.Id, pv.ProductId, pv.Sku, pv.Price, pv.CompareAtPrice, 
                   pv.Stock, pv.Attributes, pv.IsActive, pv.CreatedAt, pv.UpdatedAt,
                   p.Title as ProductTitle
            FROM ProductVariants pv
            INNER JOIN Products p ON pv.ProductId = p.Id
            WHERE pv.IsActive = 1 AND pv.Stock <= @Threshold
            ORDER BY pv.Stock ASC, p.Title";

        return await connection.QueryAsync<ProductVariant>(sql, new { Threshold = threshold });
    }

    public async Task<int> CreateProductImageAsync(ProductImage image)
    {
        using var connection = _connectionFactory.CreateConnection();
        return await CreateProductImageInternalAsync(connection, null, image);
    }

    private async Task<int> CreateProductImageInternalAsync(IDbConnection connection, IDbTransaction? transaction, ProductImage image)
    {
        const string sql = @"
            INSERT INTO ProductImages (ProductId, VariantId, ImageUrl, AltText, IsPrimary, SortOrder, CreatedAt)
            VALUES (@ProductId, @VariantId, @ImageUrl, @AltText, @IsPrimary, @SortOrder, @CreatedAt);
            SELECT CAST(SCOPE_IDENTITY() as int);";

        image.CreatedAt = DateTime.UtcNow;
        return await connection.QuerySingleAsync<int>(sql, image, transaction);
    }

    public async Task UpdateProductImageAsync(ProductImage image)
    {
        using var connection = _connectionFactory.CreateConnection();
        
        const string sql = @"
            UPDATE ProductImages 
            SET ImageUrl = @ImageUrl, 
                AltText = @AltText, 
                IsPrimary = @IsPrimary, 
                SortOrder = @SortOrder
            WHERE Id = @Id";

        await connection.ExecuteAsync(sql, image);
    }

    public async Task DeleteProductImageAsync(int imageId)
    {
        using var connection = _connectionFactory.CreateConnection();
        
        const string sql = "DELETE FROM ProductImages WHERE Id = @Id";
        await connection.ExecuteAsync(sql, new { Id = imageId });
    }

    public async Task<IEnumerable<ProductImage>> GetProductImagesAsync(int productId)
    {
        using var connection = _connectionFactory.CreateConnection();
        
        const string sql = @"
            SELECT Id, ProductId, VariantId, ImageUrl, AltText, IsPrimary, SortOrder, CreatedAt
            FROM ProductImages 
            WHERE ProductId = @ProductId
            ORDER BY SortOrder, Id";

        return await connection.QueryAsync<ProductImage>(sql, new { ProductId = productId });
    }

    public async Task<IEnumerable<Category>> GetCategoriesAsync()
    {
        using var connection = _connectionFactory.CreateConnection();
        
        const string sql = @"
            SELECT Id, Name, Description, CreatedAt, UpdatedAt
            FROM Categories 
            ORDER BY Name";

        return await connection.QueryAsync<Category>(sql);
    }

    public async Task<Category?> GetCategoryAsync(int id)
    {
        using var connection = _connectionFactory.CreateConnection();
        
        const string sql = @"
            SELECT Id, Name, Description, CreatedAt, UpdatedAt
            FROM Categories 
            WHERE Id = @Id";

        return await connection.QueryFirstOrDefaultAsync<Category>(sql, new { Id = id });
    }

    public async Task<int> CreateCategoryAsync(Category category)
    {
        using var connection = _connectionFactory.CreateConnection();
        
        const string sql = @"
            INSERT INTO Categories (Name, Description, CreatedAt)
            VALUES (@Name, @Description, @CreatedAt);
            SELECT CAST(SCOPE_IDENTITY() as int);";

        category.CreatedAt = DateTime.UtcNow;
        return await connection.QuerySingleAsync<int>(sql, category);
    }

    public async Task UpdateCategoryAsync(Category category)
    {
        using var connection = _connectionFactory.CreateConnection();
        
        const string sql = @"
            UPDATE Categories 
            SET Name = @Name, 
                Description = @Description, 
                UpdatedAt = @UpdatedAt
            WHERE Id = @Id";

        category.UpdatedAt = DateTime.UtcNow;
        await connection.ExecuteAsync(sql, category);
    }

    public async Task DeleteCategoryAsync(int id)
    {
        using var connection = _connectionFactory.CreateConnection();
        
        const string sql = "DELETE FROM Categories WHERE Id = @Id";
        await connection.ExecuteAsync(sql, new { Id = id });
    }

    private static string GetOrderByClause(string sortBy, string sortOrder)
    {
        var validSortColumns = new Dictionary<string, string>
        {
            { "title", "p.Title" },
            { "price", "(SELECT MIN(pv2.Price) FROM ProductVariants pv2 WHERE pv2.ProductId = p.Id AND pv2.IsActive = 1)" },
            { "created", "p.Id" }, // Using Id as proxy for creation order
            { "stock", "(SELECT SUM(pv2.Stock) FROM ProductVariants pv2 WHERE pv2.ProductId = p.Id AND pv2.IsActive = 1)" }
        };

        var column = validSortColumns.ContainsKey(sortBy.ToLower()) 
            ? validSortColumns[sortBy.ToLower()] 
            : validSortColumns["title"];

        var direction = sortOrder.ToLower() == "desc" ? "DESC" : "ASC";
        
        return $"ORDER BY {column} {direction}";
    }
}