using System.ComponentModel.DataAnnotations;

namespace Marketplace.Core.DTOs;

// User Profile DTO
public class UserDto
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public bool IsAdmin { get; set; }
    public DateTime CreatedAt { get; set; }
}

// User List DTO (for admin)
public class UserListDto
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public bool IsAdmin { get; set; }
    public DateTime CreatedAt { get; set; }
    public int OrderCount { get; set; }
    public decimal TotalSpent { get; set; }
}

// Update User Profile DTO
public class UpdateUserProfileDto
{
    [Required, MaxLength(100)]
    public string DisplayName { get; set; } = string.Empty;
    
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;
}

// Change Password DTO
public class ChangePasswordDto
{
    [Required]
    public string CurrentPassword { get; set; } = string.Empty;
    
    [Required, MinLength(6)]
    public string NewPassword { get; set; } = string.Empty;
    
    [Required, Compare(nameof(NewPassword))]
    public string ConfirmPassword { get; set; } = string.Empty;
}

// Admin Update User DTO
public class AdminUpdateUserDto
{
    [Required, MaxLength(100)]
    public string DisplayName { get; set; } = string.Empty;
    
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;
    
    public bool IsAdmin { get; set; }
}

// User Search DTO (for admin)
public class UserSearchDto
{
    public string? Query { get; set; }
    public bool? IsAdmin { get; set; }
    public DateTime? CreatedAfter { get; set; }
    public DateTime? CreatedBefore { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string SortBy { get; set; } = "createdAt";
    public string SortOrder { get; set; } = "desc";
}