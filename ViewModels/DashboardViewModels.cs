namespace QuizMaster.ViewModels;

public class ChartPoint
{
    public string Label { get; set; } = string.Empty;
    public decimal Value { get; set; }
}

public class AdminDashboardViewModel
{
    public int TotalStudents { get; set; }
    public int TotalQuestions { get; set; }
    public int TotalSubjects { get; set; }
    public int TotalExaminations { get; set; }
    public int TotalAttempts { get; set; }
    public int ActiveCompetitions { get; set; }
    public List<ResultListItem> RecentResults { get; set; } = new();
    public List<LeaderboardEntry> TopStudents { get; set; } = new();
    public List<ChartPoint> MonthlyAttempts { get; set; } = new();
    public List<ChartPoint> SubjectPerformance { get; set; } = new();
    public List<ChartPoint> ClassPerformance { get; set; } = new();
    public List<ChartPoint> StudentPerformance { get; set; } = new();
}

public class StudentDashboardViewModel
{
    public string FullName { get; set; } = string.Empty;
    public int? ClassGroupId { get; set; }
    public string ClassGroupName { get; set; } = "Not selected";
    public int TotalExamsAttempted { get; set; }
    public decimal AveragePercentage { get; set; }
    public int BestScore { get; set; }
    public List<AvailableExamViewModel> AvailableExams { get; set; } = new();
    public List<StudentHistoryItem> RecentResults { get; set; } = new();
    public List<LeaderboardEntry> Leaderboard { get; set; } = new();
}

public class LeaderboardEntry
{
    public int RankNo { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string ClassGroupName { get; set; } = string.Empty;
    public int ObtainedMarks { get; set; }
    public decimal Percentage { get; set; }
    public int TimeTakenSeconds { get; set; }
    public bool IsCurrentUser { get; set; }
}

public class LeaderboardViewModel
{
    public int? ExaminationId { get; set; }
    public int? ClassGroupId { get; set; }
    public int? SubjectId { get; set; }
    public string ExamName { get; set; } = "Overall Leaderboard";
    public List<LeaderboardEntry> Entries { get; set; } = new();
}
