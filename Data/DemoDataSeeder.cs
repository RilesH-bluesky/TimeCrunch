using Microsoft.AspNetCore.Identity;
using TimeCrunch.Models;

namespace TimeCrunch.Data
{
    // Optional demo data for presentations. Runs only when the app is started with --seed-demo:
    //     dotnet run --project TimeCrunch.csproj -- --seed-demo
    // It creates one account (demo / Demo1234) with tasks, tags, goals and journal entries spread
    // over the past weeks, so every page, including Analytics, has something to show. If the demo
    // account already exists nothing is changed. Tests never pass the flag, so they are unaffected.
    public static class DemoDataSeeder
    {
        public const string Username = "demo";
        public const string Password = "Demo1234";

        public static async Task SeedAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DemoDataSeeder");

            if (await userManager.FindByNameAsync(Username) is not null)
            {
                logger.LogInformation("Demo data: account '{User}' already exists, nothing seeded.", Username);
                return;
            }

            var user = new ApplicationUser { UserName = Username, Email = "demo@timecrunch.test" };
            var created = await userManager.CreateAsync(user, Password);
            if (!created.Succeeded)
            {
                logger.LogWarning("Demo data: could not create the demo account: {Errors}",
                    string.Join(" ", created.Errors.Select(e => e.Description)));
                return;
            }
            await userManager.AddToRoleAsync(user, AppRoles.User);

            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var today = DateOnly.FromDateTime(DateTime.Today);
            var now = DateTime.UtcNow;
            var owner = user.Id;

            // Tags
            var school = new Tag { Name = "School", OwnerId = owner };
            var work = new Tag { Name = "Work", OwnerId = owner };
            var health = new Tag { Name = "Health", OwnerId = owner };

            // Builds a task; completedDaysAgo marks it Completed on that day.
            TaskItem NewTask(string name, int dueInDays, TaskPriority? priority, TaskDifficulty? difficulty,
                int createdDaysAgo, int? completedDaysAgo = null, string description = "", params Tag[] tags) =>
                new()
                {
                    Name = name,
                    Description = description,
                    DueDate = today.AddDays(dueInDays),
                    Priority = priority,
                    Difficulty = difficulty,
                    CreatedUtc = now.AddDays(-createdDaysAgo),
                    Status = completedDaysAgo is null ? TaskItemStatus.NotStarted : TaskItemStatus.Completed,
                    CompletedUtc = completedDaysAgo is null ? null : now.AddDays(-completedDaysAgo.Value),
                    OwnerId = owner,
                    Tags = tags.ToList()
                };

            // Open tasks: one overdue, one in progress, the rest upcoming with mixed priority/difficulty.
            var essay = NewTask("Finish V&V essay", 0, TaskPriority.High, TaskDifficulty.Hard, 6, description: "Final draft and references", tags: school);
            var report = NewTask("Quarterly report", 2, TaskPriority.High, TaskDifficulty.Medium, 5, tags: work);
            var standup = NewTask("Prepare stand-up notes", 1, TaskPriority.Low, TaskDifficulty.Easy, 2, tags: work);
            var gym = NewTask("Gym session", 1, null, TaskDifficulty.Medium, 3, tags: health);
            var study = NewTask("Study for final exam", 5, TaskPriority.Medium, TaskDifficulty.Hard, 7, tags: school);
            var overdue = NewTask("Renew library books", -2, TaskPriority.Low, null, 10);
            var groceries = NewTask("Groceries", 3, null, null, 1);
            study.Status = TaskItemStatus.InProgress;

            // Completed tasks over the last few weeks: mostly on time, two late (for the on-time rate).
            var run1 = NewTask("Morning run 1", -20, null, TaskDifficulty.Easy, 22, 20, tags: health);
            var run2 = NewTask("Morning run 2", -13, null, TaskDifficulty.Easy, 15, 13, tags: health);
            var run3 = NewTask("Morning run 3", -6, null, TaskDifficulty.Easy, 8, 6, tags: health);
            var lab = NewTask("Lab write-up", -9, TaskPriority.High, TaskDifficulty.Hard, 14, 9, tags: school);
            var slides = NewTask("Draft presentation slides", -3, TaskPriority.Medium, TaskDifficulty.Medium, 6, 4, tags: school);
            var invoice = NewTask("Send invoice", -4, TaskPriority.High, TaskDifficulty.Easy, 5, 2, tags: work); // late
            var review = NewTask("Code review", -1, TaskPriority.Medium, TaskDifficulty.Medium, 3, 0, tags: work); // late
            var email = NewTask("Reply to advisor", 0, TaskPriority.Low, TaskDifficulty.Easy, 1, 0, tags: school);

            db.Tasks.AddRange(essay, report, standup, gym, study, overdue, groceries,
                run1, run2, run3, lab, slides, invoice, review, email);

            // Goals: one numeric, one driven by attached tasks.
            db.Goals.Add(new Goal
            {
                Name = "Run 12 times this term", Type = GoalType.Quantitative, TargetValue = 12, CurrentValue = 3,
                Status = GoalStatus.InProgress, OwnerId = owner, CreatedUtc = now.AddDays(-25),
                Tasks = new List<TaskItem> { run1, run2, run3, gym }
            });
            db.Goals.Add(new Goal
            {
                Name = "Pass the semester", Description = "All coursework in on time", Type = GoalType.Qualitative,
                Status = GoalStatus.InProgress, DueDate = today.AddDays(14), OwnerId = owner, CreatedUtc = now.AddDays(-20),
                Tasks = new List<TaskItem> { essay, study, lab, slides }
            });
            db.Goals.Add(new Goal
            {
                Name = "Set up a study routine", Type = GoalType.Qualitative, Status = GoalStatus.Achieved,
                OwnerId = owner, CreatedUtc = now.AddDays(-30)
            });

            // Journal
            db.JournalEntries.AddRange(
                new JournalEntry
                {
                    Title = "Strong start to the week", OwnerId = owner, CreatedUtc = now.AddDays(-6),
                    Content = "Finished the lab write-up early. Morning runs are helping me focus."
                },
                new JournalEntry
                {
                    Title = "Too many meetings", OwnerId = owner, CreatedUtc = now.AddDays(-3),
                    Content = "The invoice slipped because the afternoon was all meetings.\nNext time: block an hour before lunch."
                },
                new JournalEntry
                {
                    Title = "Presentation prep", OwnerId = owner, CreatedUtc = now.AddDays(-1),
                    Content = "Slides drafted. Tests are green. Tomorrow: rehearse the demo twice."
                });

            await db.SaveChangesAsync();
            logger.LogInformation("Demo data: seeded account '{User}' (password {Password}).", Username, Password);
        }
    }
}
