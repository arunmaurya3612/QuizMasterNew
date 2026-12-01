using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using QuizMaster.Models;

namespace QuizMaster.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<ClassGroup> ClassGroups => Set<ClassGroup>();
    public DbSet<Subject> Subjects => Set<Subject>();
    public DbSet<StudentProfile> StudentProfiles => Set<StudentProfile>();
    public DbSet<Question> Questions => Set<Question>();
    public DbSet<QuestionOption> QuestionOptions => Set<QuestionOption>();
    public DbSet<Examination> Examinations => Set<Examination>();
    public DbSet<ExamQuestion> ExamQuestions => Set<ExamQuestion>();
    public DbSet<ExamAttempt> ExamAttempts => Set<ExamAttempt>();
    public DbSet<StudentAnswer> StudentAnswers => Set<StudentAnswer>();
    public DbSet<Result> Results => Set<Result>();
    public DbSet<CompetitionSchedule> CompetitionSchedules => Set<CompetitionSchedule>();
    public DbSet<Leaderboard> Leaderboards => Set<Leaderboard>();
    public DbSet<VideoItem> Videos => Set<VideoItem>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(u => u.FullName).HasMaxLength(150).IsRequired();
            entity.HasOne(u => u.StudentProfile)
                  .WithOne(p => p.User)
                  .HasForeignKey<StudentProfile>(p => p.UserId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ClassGroup>(entity =>
        {
            entity.HasIndex(c => c.Code).IsUnique().HasFilter("[Code] IS NOT NULL");
            entity.HasIndex(c => c.DisplayOrder);
        });

        builder.Entity<Subject>(entity =>
        {
            entity.HasIndex(s => new { s.ClassGroupId, s.Name }).IsUnique();
            entity.HasOne(s => s.ClassGroup)
                  .WithMany(c => c.Subjects)
                  .HasForeignKey(s => s.ClassGroupId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<StudentProfile>(entity =>
        {
            entity.HasIndex(p => p.UserId).IsUnique();
            entity.HasIndex(p => p.ClassGroupId);
            entity.HasOne(p => p.ClassGroup)
                  .WithMany(c => c.StudentProfiles)
                  .HasForeignKey(p => p.ClassGroupId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Question>(entity =>
        {
            entity.HasIndex(q => new { q.ClassGroupId, q.SubjectId, q.Status });
            entity.HasOne(q => q.ClassGroup)
                  .WithMany(c => c.Questions)
                  .HasForeignKey(q => q.ClassGroupId)
                  .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(q => q.Subject)
                  .WithMany(s => s.Questions)
                  .HasForeignKey(q => q.SubjectId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<QuestionOption>(entity =>
        {
            entity.HasIndex(o => new { o.QuestionId, o.OptionOrder }).IsUnique();
            entity.HasOne(o => o.Question)
                  .WithMany(q => q.Options)
                  .HasForeignKey(o => o.QuestionId)
                  .OnDelete(DeleteBehavior.Cascade);
            entity.ToTable(table => table.HasCheckConstraint("CK_QuestionOption_OptionOrder", "[OptionOrder] BETWEEN 1 AND 4"));
        });

        builder.Entity<Examination>(entity =>
        {
            entity.HasIndex(e => new { e.ClassGroupId, e.Status, e.StartAt, e.EndAt });
            entity.HasOne(e => e.ClassGroup)
                  .WithMany(c => c.Examinations)
                  .HasForeignKey(e => e.ClassGroupId)
                  .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.Subject)
                  .WithMany(s => s.Examinations)
                  .HasForeignKey(e => e.SubjectId)
                  .OnDelete(DeleteBehavior.Restrict);
            entity.ToTable(table =>
            {
                table.HasCheckConstraint("CK_Examination_PositiveConfig", "[TotalQuestions] > 0 AND [MarksPerQuestion] > 0 AND [DurationMinutes] > 0");
                table.HasCheckConstraint("CK_Examination_DateRange", "[EndAt] > [StartAt]");
            });
        });

        builder.Entity<ExamQuestion>(entity =>
        {
            entity.HasIndex(x => new { x.ExamId, x.QuestionId }).IsUnique();
            entity.HasIndex(x => new { x.ExamId, x.DisplayOrder });
            entity.HasOne(x => x.Exam)
                  .WithMany(e => e.ExamQuestions)
                  .HasForeignKey(x => x.ExamId)
                  .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Question)
                  .WithMany(q => q.ExamQuestions)
                  .HasForeignKey(x => x.QuestionId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ExamAttempt>(entity =>
        {
            // One attempt per student per examination prevents duplicate submissions.
            entity.HasIndex(a => new { a.ExamId, a.StudentId }).IsUnique();
            entity.HasIndex(a => a.StudentId);
            entity.HasOne(a => a.Exam)
                  .WithMany(e => e.ExamAttempts)
                  .HasForeignKey(a => a.ExamId)
                  .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(a => a.Student)
                  .WithMany()
                  .HasForeignKey(a => a.StudentId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<StudentAnswer>(entity =>
        {
            entity.HasIndex(a => new { a.AttemptId, a.QuestionId }).IsUnique();
            entity.HasIndex(a => a.SelectedOptionId);
            entity.HasOne(a => a.Attempt)
                  .WithMany(t => t.StudentAnswers)
                  .HasForeignKey(a => a.AttemptId)
                  .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(a => a.Question)
                  .WithMany(q => q.StudentAnswers)
                  .HasForeignKey(a => a.QuestionId)
                  .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(a => a.SelectedOption)
                  .WithMany()
                  .HasForeignKey(a => a.SelectedOptionId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Result>(entity =>
        {
            entity.HasIndex(r => r.AttemptId).IsUnique();
            entity.HasIndex(r => new { r.StudentId, r.ExaminedAt });
            entity.HasIndex(r => new { r.ExamId, r.ObtainedMarks });
            entity.Property(r => r.Percentage).HasColumnType("decimal(5,2)");
            entity.HasOne(r => r.Attempt)
                  .WithOne(a => a.Result)
                  .HasForeignKey<Result>(r => r.AttemptId)
                  .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(r => r.Exam)
                  .WithMany(e => e.Results)
                  .HasForeignKey(r => r.ExamId)
                  .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(r => r.Student)
                  .WithMany()
                  .HasForeignKey(r => r.StudentId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<CompetitionSchedule>(entity =>
        {
            entity.HasIndex(s => new { s.ExaminationId, s.StartAt, s.EndAt });
            entity.HasOne(s => s.Examination)
                  .WithMany(e => e.CompetitionSchedules)
                  .HasForeignKey(s => s.ExaminationId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Leaderboard>(entity =>
        {
            entity.HasIndex(l => new { l.ExaminationId, l.StudentId }).IsUnique();
            entity.HasIndex(l => new { l.ExaminationId, l.RankNo });
            entity.Property(l => l.Percentage).HasColumnType("decimal(5,2)");
            entity.HasOne(l => l.Examination)
                  .WithMany(e => e.Leaderboards)
                  .HasForeignKey(l => l.ExaminationId)
                  .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(l => l.Student)
                  .WithMany()
                  .HasForeignKey(l => l.StudentId)
                  .OnDelete(DeleteBehavior.Restrict);
            // Restrict avoids multiple cascade paths from Examination through Attempts/Results.
            // LeaderboardService rebuilds rows when a result is published or republished.
            entity.HasOne(l => l.Result)
                  .WithMany()
                  .HasForeignKey(l => l.ResultId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<VideoItem>(entity =>
        {
            entity.HasIndex(v => new { v.IsActive, v.DisplayOrder });
            entity.HasIndex(v => v.ClassGroupId);
            entity.HasIndex(v => v.SubjectId);
            entity.Property(v => v.YouTubeUrl).IsRequired().HasMaxLength(500);
            entity.Property(v => v.YouTubeId).IsRequired().HasMaxLength(20);
            entity.HasOne(v => v.ClassGroup)
                  .WithMany()
                  .HasForeignKey(v => v.ClassGroupId)
                  .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(v => v.Subject)
                  .WithMany()
                  .HasForeignKey(v => v.SubjectId)
                  .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
