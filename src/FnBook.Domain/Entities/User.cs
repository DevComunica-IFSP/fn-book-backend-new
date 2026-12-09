namespace FnBook.Domain.Entities;

public class User
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string? ProfilePicture { get; set; }
    public DateOnly? BirthDate { get; set; }
    public Guid? StateId { get; set; }
    public string UserType { get; set; } = string.Empty;
    public int ContributorScore { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
