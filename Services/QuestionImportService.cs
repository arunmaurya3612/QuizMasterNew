using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using QuizMaster.Data;
using QuizMaster.Models;

namespace QuizMaster.Services;

public class QuestionImportService : IQuestionImportService
{
    private readonly ApplicationDbContext _db;

    public QuestionImportService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<(int Imported, List<string> Errors)> ImportAsync(Stream stream, string createdBy)
    {
        var errors = new List<string>();
        var imported = 0;

        using var workbook = new XLWorkbook(stream);
        var worksheet = workbook.Worksheets.FirstOrDefault();
        if (worksheet is null)
        {
            errors.Add("The workbook does not contain a worksheet.");
            return (0, errors);
        }

        var headers = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var lastColumn = worksheet.LastColumnUsed()?.ColumnNumber() ?? 0;
        for (var col = 1; col <= lastColumn; col++)
        {
            var value = worksheet.Cell(1, col).GetString().Trim();
            if (!string.IsNullOrWhiteSpace(value))
            {
                headers[value] = col;
            }
        }

        string[] required = { "Class Group", "Subject", "Question", "Option A", "Option B", "Option C", "Option D", "Correct Option" };
        foreach (var header in required)
        {
            if (!headers.ContainsKey(header))
            {
                errors.Add($"Missing required column: {header}");
            }
        }

        if (errors.Count > 0)
        {
            return (0, errors);
        }

        int Col(string name) => headers.TryGetValue(name, out var index) ? index : 0;

        var groupCache = await _db.ClassGroups.AsNoTracking().ToListAsync();
        var subjectCache = await _db.Subjects.AsNoTracking().ToListAsync();

        foreach (var row in worksheet.RowsUsed().Skip(1))
        {
            var rowNumber = row.RowNumber();
            var questionText = Get(row, Col("Question"));
            if (string.IsNullOrWhiteSpace(questionText))
            {
                continue;
            }

            var groupValue = Get(row, Col("Class Group"));
            var subjectValue = Get(row, Col("Subject"));
            var group = groupCache.FirstOrDefault(g =>
                g.Name.Equals(groupValue, StringComparison.OrdinalIgnoreCase) ||
                g.Code.Equals(groupValue, StringComparison.OrdinalIgnoreCase));

            if (group is null)
            {
                errors.Add($"Row {rowNumber}: unknown class group '{groupValue}'.");
                continue;
            }

            var subject = subjectCache.FirstOrDefault(s =>
                s.ClassGroupId == group.Id &&
                (s.Name.Equals(subjectValue, StringComparison.OrdinalIgnoreCase) ||
                 s.Code.Equals(subjectValue, StringComparison.OrdinalIgnoreCase)));

            if (subject is null)
            {
                errors.Add($"Row {rowNumber}: unknown subject '{subjectValue}' for {group.Name}.");
                continue;
            }

            var options = new[]
            {
                Get(row, Col("Option A")),
                Get(row, Col("Option B")),
                Get(row, Col("Option C")),
                Get(row, Col("Option D"))
            };

            if (options.Any(string.IsNullOrWhiteSpace))
            {
                errors.Add($"Row {rowNumber}: all four options are required.");
                continue;
            }

            if (!TryParseCorrectOption(Get(row, Col("Correct Option")), out var correctOption))
            {
                errors.Add($"Row {rowNumber}: correct option must be A, B, C, D or 1-4.");
                continue;
            }

            var difficultyText = Col("Difficulty") > 0 ? Get(row, Col("Difficulty")) : "Medium";
            if (!Enum.TryParse<DifficultyLevel>(difficultyText, true, out var difficulty))
            {
                difficulty = DifficultyLevel.Medium;
            }

            var question = new Question
            {
                Title = questionText.Trim(),
                ClassGroupId = group.Id,
                SubjectId = subject.Id,
                DifficultyLevel = difficulty,
                Status = QuestionStatus.Active,
                Explanation = Col("Explanation") > 0 ? NullIfEmpty(Get(row, Col("Explanation"))) : null,
                CreatedBy = createdBy,
                CreatedDate = DateTime.UtcNow
            };

            for (var index = 0; index < 4; index++)
            {
                question.Options.Add(new QuestionOption
                {
                    OptionText = options[index].Trim(),
                    OptionOrder = index + 1,
                    IsCorrect = index + 1 == correctOption,
                    CreatedDate = DateTime.UtcNow
                });
            }

            _db.Questions.Add(question);
            imported++;
        }

        if (imported > 0)
        {
            await _db.SaveChangesAsync();
        }

        return (imported, errors);
    }

    private static string Get(IXLRow row, int column) => column == 0 ? string.Empty : row.Cell(column).GetString().Trim();

    private static string? NullIfEmpty(string value) => string.IsNullOrWhiteSpace(value) ? null : value;

    private static bool TryParseCorrectOption(string value, out int option)
    {
        option = 0;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var text = value.Trim();
        if (int.TryParse(text, out option))
        {
            return option is >= 1 and <= 4;
        }

        if (text.Length == 1)
        {
            option = char.ToUpperInvariant(text[0]) switch
            {
                'A' => 1,
                'B' => 2,
                'C' => 3,
                'D' => 4,
                _ => 0
            };
        }

        return option is >= 1 and <= 4;
    }
}
