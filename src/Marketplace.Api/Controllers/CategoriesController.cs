using Marketplace.Core.DTOs;
using Marketplace.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Marketplace.Api.Controllers;

/// <summary>
/// Categories controller providing category management functionality.
/// Public endpoints for browsing categories, admin endpoints for management.
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
public class CategoriesController : ControllerBase
{
    private readonly IProductService _productService;
    private readonly ILogger<CategoriesController> _logger;

    public CategoriesController(IProductService productService, ILogger<CategoriesController> logger)
    {
        _productService = productService;
        _logger = logger;
    }

    /// <summary>
    /// Gets all categories. Public endpoint.
    /// </summary>
    /// <returns>List of all categories</returns>
    [HttpGet]
    public async Task<ActionResult<ApiResponse<IEnumerable<CategoryDto>>>> GetCategories()
    {
        try
        {
            var categories = await _productService.GetCategoriesAsync();
            
            return Ok(ApiResponse<IEnumerable<CategoryDto>>.SuccessResult(categories));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving categories");
            return StatusCode(500, ApiResponse<IEnumerable<CategoryDto>>.ErrorResult("An internal error occurred"));
        }
    }

    /// <summary>
    /// Gets a specific category by ID. Public endpoint.
    /// </summary>
    /// <param name="id">Category ID</param>
    /// <returns>Category details</returns>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiResponse<CategoryDto>>> GetCategory(int id)
    {
        try
        {
            if (id <= 0)
            {
                return BadRequest(ApiResponse<CategoryDto>.ErrorResult("Invalid category ID"));
            }

            var category = await _productService.GetCategoryAsync(id);
            
            if (category == null)
            {
                return NotFound(ApiResponse<CategoryDto>.ErrorResult("Category not found"));
            }

            return Ok(ApiResponse<CategoryDto>.SuccessResult(category));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving category {CategoryId}", id);
            return StatusCode(500, ApiResponse<CategoryDto>.ErrorResult("An internal error occurred"));
        }
    }

    // Admin-only endpoints below this point

    /// <summary>
    /// Creates a new category. Admin only.
    /// </summary>
    /// <param name="dto">Category creation data</param>
    /// <returns>Created category ID</returns>
    [HttpPost]
    [Authorize]
    public async Task<ActionResult<ApiResponse<int>>> CreateCategory([FromBody] CreateCategoryDto dto)
    {
        try
        {
            if (!IsAdmin())
            {
                return Forbid();
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(ApiResponse<int>.ValidationErrorResult(
                    ModelState.ToDictionary(
                        kvp => kvp.Key,
                        kvp => kvp.Value?.Errors.Select(e => e.ErrorMessage).ToArray() ?? Array.Empty<string>()
                    )));
            }

            var categoryId = await _productService.CreateCategoryAsync(dto);
            
            _logger.LogInformation("Category created by admin {UserId}: {CategoryId}", GetCurrentUserId(), categoryId);
            
            return CreatedAtAction(nameof(GetCategory), new { id = categoryId }, 
                ApiResponse<int>.SuccessResult(categoryId));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse<int>.ErrorResult(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating category");
            return StatusCode(500, ApiResponse<int>.ErrorResult("An internal error occurred"));
        }
    }

    /// <summary>
    /// Updates an existing category. Admin only.
    /// </summary>
    /// <param name="id">Category ID</param>
    /// <param name="dto">Category update data</param>
    /// <returns>Success status</returns>
    [HttpPut("{id:int}")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<object>>> UpdateCategory(int id, [FromBody] CreateCategoryDto dto)
    {
        try
        {
            if (!IsAdmin())
            {
                return Forbid();
            }

            if (id <= 0)
            {
                return BadRequest(ApiResponse<object>.ErrorResult("Invalid category ID"));
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(ApiResponse<object>.ValidationErrorResult(
                    ModelState.ToDictionary(
                        kvp => kvp.Key,
                        kvp => kvp.Value?.Errors.Select(e => e.ErrorMessage).ToArray() ?? Array.Empty<string>()
                    )));
            }

            await _productService.UpdateCategoryAsync(id, dto);
            
            _logger.LogInformation("Category {CategoryId} updated by admin {UserId}", id, GetCurrentUserId());
            
            return Ok(ApiResponse<object>.SuccessResult(new { message = "Category updated successfully" }));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse<object>.ErrorResult(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating category {CategoryId}", id);
            return StatusCode(500, ApiResponse<object>.ErrorResult("An internal error occurred"));
        }
    }

    /// <summary>
    /// Deletes a category. Admin only.
    /// </summary>
    /// <param name="id">Category ID</param>
    /// <returns>Success status</returns>
    [HttpDelete("{id:int}")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<object>>> DeleteCategory(int id)
    {
        try
        {
            if (!IsAdmin())
            {
                return Forbid();
            }

            if (id <= 0)
            {
                return BadRequest(ApiResponse<object>.ErrorResult("Invalid category ID"));
            }

            await _productService.DeleteCategoryAsync(id);
            
            _logger.LogInformation("Category {CategoryId} deleted by admin {UserId}", id, GetCurrentUserId());
            
            return Ok(ApiResponse<object>.SuccessResult(new { message = "Category deleted successfully" }));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse<object>.ErrorResult(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting category {CategoryId}", id);
            return StatusCode(500, ApiResponse<object>.ErrorResult("An internal error occurred"));
        }
    }

    // Helper methods
    private bool IsAdmin()
    {
        return User.FindFirst("isAdmin")?.Value == "True";
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst("userId")?.Value;
        return Guid.TryParse(userIdClaim, out var userId) ? userId : Guid.Empty;
    }
}