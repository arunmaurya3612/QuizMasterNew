using System.ComponentModel.DataAnnotations;

namespace QuizMaster.Models;

public class QuestionOption
{
    public int Id { get; set; }

    public int QuestionId { get; set; }

    [Required]
    [StringLength(300)]
    [Display(Name = "Option")]
    public string OptionText { get; set; } = string.Empty;

    [Display(Name = "Order")]
    public int OptionOrder { get; set; }

    [Display(Name = "Correct Answer")]
    public bool IsCorrect { get; set; }

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    public DateTime? ModifiedDate { get; set; }

    public Question? Question { get; set; }
}
