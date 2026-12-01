using Microsoft.AspNetCore.Identity;

namespace QuizMaster.Models;

public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    public DateTime? ModifiedDate { get; set; }

    public StudentProfile? StudentProfile { get; set; }
}
