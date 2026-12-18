using Microsoft.AspNetCore.Identity;

namespace CAMS.Data
{
    public static class IdentitySeeder
    {
        public static async Task InitializeAsync(
            IServiceProvider services,
            IConfiguration configuration)
        {
            using var scope = services.CreateScope();

            var roleManager = scope.ServiceProvider
                .GetRequiredService<RoleManager<IdentityRole>>();

            var userManager = scope.ServiceProvider
                .GetRequiredService<UserManager<ApplicationUser>>();

            // Default CAMS roles
            string[] roles =
            {
                "Admin",
                "Manager",
                "Treasurer",
                "Owner",
                "Tenant"
            };

            // Create default roles if they do not exist
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    var result = await roleManager.CreateAsync(
                        new IdentityRole(role));

                    EnsureSuccess(result);
                }
            }

            // Check whether an Admin already exists
            var admins = await userManager
                .GetUsersInRoleAsync("Admin");

            if (admins.Count > 0)
            {
                return;
            }

            // Fetch Admin credentials
            var email = configuration["SeedAdmin:Email"]
                ?? throw new InvalidOperationException(
                    "Admin email is not configured.");

            var password = configuration["SeedAdmin:Password"]
                ?? throw new InvalidOperationException(
                    "Admin password is not configured.");

            var context = scope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            // Account creation and role assignment transaction
            await using var transaction =
                await context.Database.BeginTransactionAsync();

            // Create Admin user
            var admin = new ApplicationUser
            {
                UserName = "admin",
                Email = email
            };

            // Save Admin account
            var createResult = await userManager
                .CreateAsync(admin, password);

            EnsureSuccess(createResult);

            // Assign Admin role
            var roleResult = await userManager
                .AddToRoleAsync(admin, "Admin");

            EnsureSuccess(roleResult);

            // Commit account and role assignment
            await transaction.CommitAsync();
        }

        private static void EnsureSuccess(IdentityResult result)
        {
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    string.Join("; ",
                        result.Errors.Select(e => e.Description)));
            }
        }
    }
}