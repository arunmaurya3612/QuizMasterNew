using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using QuizMaster.Models;

namespace QuizMaster.Data;

public static class DbInitializer
{
    private sealed record SeedQuestion(
        string Title,
        string OptionA,
        string OptionB,
        string OptionC,
        string OptionD,
        int CorrectOption,
        string Explanation,
        DifficultyLevel Difficulty);

    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var services = scope.ServiceProvider;
        var db = services.GetRequiredService<ApplicationDbContext>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var configuration = services.GetRequiredService<IConfiguration>();

        await db.Database.MigrateAsync();

        foreach (var roleName in new[] { "Admin", "Student" })
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new IdentityRole(roleName));
            }
        }

        await SeedClassGroupsAsync(db);
        await SeedSubjectsAsync(db);
        await SeedQuestionsAsync(db);

        var groups = await db.ClassGroups.OrderBy(group => group.DisplayOrder).ToListAsync();
        var defaultGroup = groups.FirstOrDefault(group => group.Code == "6-8") ?? groups.First();

        var adminEmail = configuration["Seed:AdminEmail"] ?? "admin@quizmaster.com";
        var adminPassword = configuration["Seed:AdminPassword"] ?? "Admin@123";
        var studentEmail = configuration["Seed:StudentEmail"] ?? "student@quizmaster.com";
        var studentPassword = configuration["Seed:StudentPassword"] ?? "Student@123";

        await EnsureUserAsync(userManager, adminEmail, adminPassword, "Quiz Master Admin", "Admin");
        var student = await EnsureUserAsync(userManager, studentEmail, studentPassword, "Demo Student", "Student");

        if (!await db.StudentProfiles.AnyAsync(profile => profile.UserId == student.Id))
        {
            db.StudentProfiles.Add(new StudentProfile
            {
                UserId = student.Id,
                ClassGroupId = defaultGroup.Id,
                RollNumber = "QM-001",
                CreatedDate = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        }

        await SeedExaminationsAsync(db, groups);
    }

    private static async Task SeedClassGroupsAsync(ApplicationDbContext db)
    {
        if (await db.ClassGroups.AnyAsync())
        {
            return;
        }

        db.ClassGroups.AddRange(
            new ClassGroup { Name = "Class 6 to 8", Code = "6-8", DisplayOrder = 1, IsActive = true },
            new ClassGroup { Name = "Class 9 to 10", Code = "9-10", DisplayOrder = 2, IsActive = true },
            new ClassGroup { Name = "Class 11 to 12", Code = "11-12", DisplayOrder = 3, IsActive = true },
            new ClassGroup { Name = "Other Classes", Code = "OTHER", DisplayOrder = 4, IsActive = true });

        await db.SaveChangesAsync();
    }

    private static async Task SeedSubjectsAsync(ApplicationDbContext db)
    {
        if (await db.Subjects.AnyAsync())
        {
            return;
        }

        var groups = await db.ClassGroups.ToListAsync();
        var subjectMap = new Dictionary<string, string[]>
        {
            ["6-8"] = new[] { "Mathematics", "Science", "English", "Hindi", "Social Science", "Computer" },
            ["9-10"] = new[] { "Mathematics", "Science", "English", "Hindi", "Social Science", "Computer" },
            ["11-12"] = new[] { "Physics", "Chemistry", "Biology", "Accountancy", "Economics", "English", "Mathematics", "Computer" },
            ["OTHER"] = new[] { "General" }
        };

        foreach (var group in groups)
        {
            if (!subjectMap.TryGetValue(group.Code, out var names))
            {
                continue;
            }

            foreach (var name in names)
            {
                db.Subjects.Add(new Subject
                {
                    Name = name,
                    Code = name.Length >= 3 ? name[..3].ToUpperInvariant() : name.ToUpperInvariant(),
                    ClassGroupId = group.Id,
                    IsActive = true,
                    CreatedDate = DateTime.UtcNow
                });
            }
        }

        await db.SaveChangesAsync();
    }

    private static async Task SeedQuestionsAsync(ApplicationDbContext db)
    {
        if (await db.Questions.AnyAsync())
        {
            return;
        }

        var bank = QuestionBank;
        var subjects = await db.Subjects.ToListAsync();

        foreach (var subject in subjects)
        {
            if (!bank.TryGetValue(subject.Name, out var questions))
            {
                questions = bank["General"];
            }

            foreach (var question in questions)
            {
                db.Questions.Add(new Question
                {
                    Title = question.Title,
                    ClassGroupId = subject.ClassGroupId,
                    SubjectId = subject.Id,
                    DifficultyLevel = question.Difficulty,
                    Status = QuestionStatus.Active,
                    Explanation = question.Explanation,
                    CreatedBy = "Seeder",
                    CreatedDate = DateTime.UtcNow,
                    Options = new List<QuestionOption>
                    {
                        new() { OptionText = question.OptionA, OptionOrder = 1, IsCorrect = question.CorrectOption == 1 },
                        new() { OptionText = question.OptionB, OptionOrder = 2, IsCorrect = question.CorrectOption == 2 },
                        new() { OptionText = question.OptionC, OptionOrder = 3, IsCorrect = question.CorrectOption == 3 },
                        new() { OptionText = question.OptionD, OptionOrder = 4, IsCorrect = question.CorrectOption == 4 }
                    }
                });
            }
        }

        await db.SaveChangesAsync();
    }

    private static async Task SeedExaminationsAsync(ApplicationDbContext db, List<ClassGroup> groups)
    {
        if (await db.Examinations.AnyAsync())
        {
            return;
        }

        var subjects = await db.Subjects.ToListAsync();
        var now = DateTime.UtcNow;

        foreach (var group in groups.Where(group => group.Code != "OTHER"))
        {
            await CreateExamAsync(
                db,
                $"{group.Name} - All Subjects Quiz",
                group,
                null,
                ExamType.AllSubjects,
                12,
                20,
                0,
                now);

            var subject = subjects.FirstOrDefault(item => item.ClassGroupId == group.Id);
            if (subject is not null)
            {
                await CreateExamAsync(
                    db,
                    $"{group.Name} - {subject.Name} Quiz",
                    group,
                    subject,
                    ExamType.SubjectWise,
                    3,
                    10,
                    1,
                    now);
            }
        }
    }

    private static async Task CreateExamAsync(
        ApplicationDbContext db,
        string name,
        ClassGroup group,
        Subject? subject,
        ExamType examType,
        int requestedCount,
        int durationMinutes,
        int negativeMarks,
        DateTime now)
    {
        var query = db.Questions
            .Where(question =>
                question.Status == QuestionStatus.Active &&
                question.ClassGroupId == group.Id);

        if (subject is not null)
        {
            query = query.Where(question => question.SubjectId == subject.Id);
        }

        var pool = await query
            .OrderBy(question => Guid.NewGuid())
            .Take(requestedCount)
            .ToListAsync();

        if (pool.Count == 0)
        {
            return;
        }

        const int marksPerQuestion = 1;
        var exam = new Examination
        {
            Name = name,
            ClassGroupId = group.Id,
            SubjectId = subject?.Id,
            ExamType = examType,
            TotalQuestions = pool.Count,
            TotalMarks = pool.Count * marksPerQuestion,
            MarksPerQuestion = marksPerQuestion,
            NegativeMarks = negativeMarks,
            DurationMinutes = durationMinutes,
            StartAt = now.AddDays(-1),
            EndAt = now.AddDays(30),
            PassingPercentage = 40,
            Status = ExamStatus.Live,
            ShuffleQuestions = true,
            ShuffleOptions = false,
            ShowAnswerReview = true,
            IsPublished = true,
            CreatedDate = now
        };

        for (var index = 0; index < pool.Count; index++)
        {
            exam.ExamQuestions.Add(new ExamQuestion
            {
                QuestionId = pool[index].Id,
                Marks = marksPerQuestion,
                DisplayOrder = index + 1
            });
        }

        exam.CompetitionSchedules.Add(new CompetitionSchedule
        {
            Title = name + " Schedule",
            Description = "Open competition window for " + name,
            StartAt = exam.StartAt,
            EndAt = exam.EndAt,
            IsActive = true,
            CreatedDate = now
        });

        db.Examinations.Add(exam);
        await db.SaveChangesAsync();
    }

    private static async Task<ApplicationUser> EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string password,
        string fullName,
        string role)
    {
        var user = await userManager.FindByEmailAsync(email);

        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = fullName,
                CreatedDate = DateTime.UtcNow
            };

            var created = await userManager.CreateAsync(user, password);
            if (!created.Succeeded)
            {
                throw new InvalidOperationException(
                    "Unable to create seed user " + email + ": " +
                    string.Join("; ", created.Errors.Select(error => error.Description)));
            }
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            await userManager.AddToRoleAsync(user, role);
        }

        return user;
    }

    private static readonly Dictionary<string, List<SeedQuestion>> QuestionBank = new()
    {
        ["Mathematics"] = new()
        {
            new("What is the value of 7 × 8?", "54", "56", "63", "48", 2, "7 multiplied by 8 equals 56.", DifficultyLevel.Easy),
            new("What is the perimeter of a rectangle with length 12 cm and width 5 cm?", "17 cm", "34 cm", "60 cm", "24 cm", 2, "Perimeter = 2 × (12 + 5) = 34 cm.", DifficultyLevel.Medium),
            new("If x + 5 = 12, what is x?", "5", "7", "17", "12", 2, "Subtract 5 from both sides: x = 7.", DifficultyLevel.Easy)
        },
        ["Science"] = new()
        {
            new("Which planet is known as the Red Planet?", "Venus", "Mars", "Jupiter", "Mercury", 2, "Mars appears red due to iron oxide on its surface.", DifficultyLevel.Easy),
            new("What is the chemical symbol for water?", "H2O", "CO2", "O2", "NaCl", 1, "Water is made of two hydrogen atoms and one oxygen atom.", DifficultyLevel.Easy),
            new("Which force keeps planets in orbit around the Sun?", "Magnetism", "Friction", "Gravity", "Tension", 3, "Gravitational attraction governs orbital motion.", DifficultyLevel.Medium)
        },
        ["English"] = new()
        {
            new("Choose the correct plural of 'child'.", "Childs", "Children", "Childes", "Child", 2, "The irregular plural of child is children.", DifficultyLevel.Easy),
            new("Which word is a synonym of 'brave'?", "Timid", "Courageous", "Shy", "Weak", 2, "Courageous means brave.", DifficultyLevel.Medium),
            new("Identify the verb: 'She reads every morning.'", "She", "Reads", "Every", "Morning", 2, "'Reads' is the action word.", DifficultyLevel.Easy)
        },
        ["Hindi"] = new()
        {
            new("What is the Hindi word for 'Sun'?", "चाँद", "सूर्य", "तारा", "आकाश", 2, "सूर्य is the Hindi word for Sun.", DifficultyLevel.Easy),
            new("Which of these is a vowel in Hindi?", "क", "ख", "अ", "ग", 3, "अ is a Hindi vowel.", DifficultyLevel.Easy),
            new("What is the opposite of 'दिन'?", "रात", "सुबह", "शाम", "दोपहर", 1, "The opposite of day (दिन) is night (रात).", DifficultyLevel.Medium)
        },
        ["Social Science"] = new()
        {
            new("Which is the capital city of India?", "Mumbai", "New Delhi", "Kolkata", "Chennai", 2, "New Delhi is the capital of India.", DifficultyLevel.Easy),
            new("Which Article of the Indian Constitution deals with the Right to Equality?", "Article 14", "Article 19", "Article 21", "Article 32", 1, "Article 14 guarantees equality before law.", DifficultyLevel.Medium),
            new("Which river is known as the 'Ganga of the South'?", "Godavari", "Krishna", "Kaveri", "Narmada", 1, "The Godavari is often called the Ganga of the South.", DifficultyLevel.Hard)
        },
        ["Computer"] = new()
        {
            new("What does CPU stand for?", "Central Processing Unit", "Computer Personal Unit", "Central Program Utility", "Core Processing Unit", 1, "CPU means Central Processing Unit.", DifficultyLevel.Easy),
            new("Which of these is an operating system?", "MS Word", "Windows", "Excel", "Chrome", 2, "Windows is an operating system.", DifficultyLevel.Easy),
            new("What does 'HTTP' primarily define?", "A file format", "A transfer protocol", "A database engine", "A programming language", 2, "HTTP is the protocol used for web communication.", DifficultyLevel.Medium)
        },
        ["Physics"] = new()
        {
            new("What is the SI unit of force?", "Joule", "Newton", "Watt", "Pascal", 2, "Force is measured in newtons.", DifficultyLevel.Easy),
            new("What is the acceleration due to gravity on Earth approximately?", "9.8 m/s²", "1.6 m/s²", "3.7 m/s²", "24.8 m/s²", 1, "Earth's gravity is about 9.8 m/s².", DifficultyLevel.Medium),
            new("Which law states that every action has an equal and opposite reaction?", "First law", "Second law", "Third law", "Law of gravitation", 3, "Newton's third law describes action and reaction.", DifficultyLevel.Medium)
        },
        ["Chemistry"] = new()
        {
            new("What is the atomic number of carbon?", "6", "8", "12", "14", 1, "Carbon has six protons.", DifficultyLevel.Easy),
            new("Which acid is found in the stomach?", "Hydrochloric acid", "Sulphuric acid", "Nitric acid", "Acetic acid", 1, "Gastric juice contains hydrochloric acid.", DifficultyLevel.Medium),
            new("What type of bond is formed by sharing of electrons?", "Ionic", "Covalent", "Metallic", "Hydrogen", 2, "Covalent bonds involve shared electrons.", DifficultyLevel.Medium)
        },
        ["Biology"] = new()
        {
            new("Which organelle is known as the powerhouse of the cell?", "Nucleus", "Mitochondria", "Ribosome", "Golgi body", 2, "Mitochondria produce ATP.", DifficultyLevel.Easy),
            new("What is the process by which plants make food?", "Respiration", "Photosynthesis", "Digestion", "Transpiration", 2, "Plants synthesize food using sunlight.", DifficultyLevel.Easy),
            new("Which blood cells help fight infection?", "Red blood cells", "White blood cells", "Platelets", "Plasma", 2, "White blood cells are part of the immune response.", DifficultyLevel.Medium)
        },
        ["Accountancy"] = new()
        {
            new("Which accounting equation is correct?", "Assets = Liabilities + Capital", "Assets = Capital - Liabilities", "Assets + Liabilities = Capital", "Assets = Liabilities - Capital", 1, "The basic equation is Assets = Liabilities + Capital.", DifficultyLevel.Medium),
            new("Where are credit purchases recorded?", "Sales Day Book", "Purchase Day Book", "Cash Book", "Ledger only", 2, "Credit purchases are entered in the Purchase Day Book.", DifficultyLevel.Medium),
            new("What is depreciation?", "Increase in asset value", "Fall in asset value", "A liability", "A type of income", 2, "Depreciation is the gradual reduction in asset value.", DifficultyLevel.Easy)
        },
        ["Economics"] = new()
        {
            new("What does GDP measure?", "Total population", "Total value of final goods and services", "Unemployment rate", "Interest rate", 2, "GDP measures economic output.", DifficultyLevel.Medium),
            new("When demand rises and supply stays constant, price usually:", "Falls", "Rises", "Stays same", "Becomes zero", 2, "Higher demand with constant supply pushes prices up.", DifficultyLevel.Easy),
            new("Which type of economy is driven mainly by market forces?", "Command", "Market", "Mixed", "Traditional", 2, "Market economies rely on supply and demand.", DifficultyLevel.Medium)
        },
        ["General"] = new()
        {
            new("Which of the following is a primary colour?", "Green", "Red", "Purple", "Brown", 2, "Red is one of the primary colours.", DifficultyLevel.Easy),
            new("How many days are there in a leap year?", "365", "366", "360", "364", 2, "A leap year has 366 days.", DifficultyLevel.Easy),
            new("Which direction does the sun rise?", "East", "West", "North", "South", 1, "The sun rises in the east.", DifficultyLevel.Easy)
        }
    };
}
