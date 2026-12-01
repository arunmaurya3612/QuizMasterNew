namespace QuizMaster.Models;

public class Leaderboard
{
    public int Id { get; set; }

    public int ExaminationId { get; set; }

    public string StudentId { get; set; } = string.Empty;

    public int ResultId { get; set; }

    public int RankNo { get; set; }

    public int ObtainedMarks { get; set; }

    public decimal Percentage { get; set; }

    public int TimeTakenSeconds { get; set; }

    public DateTime UpdatedDate { get; set; } = DateTime.UtcNow;

    public Examination? Examination { get; set; }
    public ApplicationUser? Student { get; set; }
    public Result? Result { get; set; }
}
