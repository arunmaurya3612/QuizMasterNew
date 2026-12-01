using System.ComponentModel.DataAnnotations;
using QuizMaster.Models;

namespace QuizMaster.ViewModels;

public class LoginViewModel
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required, DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Remember me")]
    public bool RememberMe { get; set; }

    public string? ReturnUrl { get; set; }
}

public class RegisterViewModel
{
    [Required]
    [StringLength(150)]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    [Display(Name = "Roll Number")]
    public string? RollNumber { get; set; }

    [Display(Name = "Class Group")]
    public int? ClassGroupId { get; set; }

    [Required, StringLength(100)]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [Display(Name = "Confirm Password")]
    [Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class CreateStudentViewModel
{
    [Required, StringLength(150)]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(100)]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Class Group")]
    public int? ClassGroupId { get; set; }

    [StringLength(50)]
    [Display(Name = "Roll Number")]
    public string? RollNumber { get; set; }
}

public class EditStudentViewModel
{
    public string Id { get; set; } = string.Empty;

    [Required, StringLength(150)]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Phone]
    public string? PhoneNumber { get; set; }

    [Display(Name = "Class Group")]
    public int? ClassGroupId { get; set; }

    [StringLength(50)]
    [Display(Name = "Roll Number")]
    public string? RollNumber { get; set; }
}

public class StudentProfileViewModel
{
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(150)]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Phone]
    public string? PhoneNumber { get; set; }

    [Display(Name = "Class Group")]
    public int? ClassGroupId { get; set; }

    [StringLength(50)]
    [Display(Name = "Roll Number")]
    public string? RollNumber { get; set; }
}

public class StudentUserListItem
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? ClassGroupName { get; set; }
    public string? RollNumber { get; set; }
    public DateTime CreatedDate { get; set; }
}
