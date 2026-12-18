namespace HospitalSystem.Models.ViewModels;

public class UserRowViewModel
{
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class UserListViewModel
{
    public List<UserRowViewModel> Users { get; set; } = new();
    public string? Search { get; set; }
    public UserRole? Role { get; set; }
    public int CurrentPage { get; set; }
    public int TotalPages { get; set; }
    public int PageSize { get; set; }
}