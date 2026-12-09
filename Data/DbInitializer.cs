using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TimeCrunch.Models;

namespace TimeCrunch.Data
{
    public static class DbInitializer
    {

        // Creates/updates the SQLite database and makes sure the User and Admin roles exist.
        
        public static async Task InitializeAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            if (db.Database.GetMigrations().Any())
            {
                await db.Database.MigrateAsync();
            }
            else
            {
                await db.Database.EnsureCreatedAsync();
            }

            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            foreach (var role in new[] { AppRoles.User, AppRoles.Admin })
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }
        }
    }
}
