namespace QuizMaster.Models;

public enum DifficultyLevel
{
    Easy,
    Medium,
    Hard
}

public enum QuestionStatus
{
    Active,
    Inactive
}

public enum ExamType
{
    SubjectWise,
    AllSubjects
}

public enum ExamStatus
{
    Draft,
    Scheduled,
    Live,
    Completed,
    Cancelled
}

public enum AttemptStatus
{
    InProgress,
    Submitted,
    AutoSubmitted,
    Expired
}

public enum ResultStatus
{
    Pass,
    Fail,
    Pending
}
