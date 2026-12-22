
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using SchoolManagementSystem.Authorization;

namespace SchoolManagementSystem.Data
{
    public static class IdentitySeeder
    {
        public static async Task SeedRolesAsync(
            IServiceProvider serviceProvider,
            IConfiguration configuration)
        {
            var roleManager = serviceProvider
                .GetRequiredService<RoleManager<IdentityRole>>();

            var userManager = serviceProvider
                .GetRequiredService<UserManager<Models.ApplicationUser>>();

            string[] roles =
            {
                RoleConstants.SuperAdmin,
                RoleConstants.SupportAdmin
            };

            // Create platform roles if they do not exist.
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    var result = await roleManager.CreateAsync(
                        new IdentityRole(role));

                    if (!result.Succeeded)
                    {
                        var errors = string.Join(
                            ", ",
                            result.Errors.Select(e => e.Description));

                        throw new Exception(
                            $"Failed to create role {role}: {errors}");
                    }
                }
            }

            // Find the account configured as the initial SuperAdmin.
            var adminEmail = configuration[
                "InitialSuperAdmin:Email"];

            if (string.IsNullOrWhiteSpace(adminEmail))
            {
                return;
            }

            var adminUser = await userManager.FindByEmailAsync(
                adminEmail.Trim());

            // The account must be registered before it can be promoted.
            if (adminUser == null)
            {
                return;
            }

            if (!await userManager.IsInRoleAsync(
                adminUser,
                RoleConstants.SuperAdmin))
            {
                var result = await userManager.AddToRoleAsync(
                    adminUser,
                    RoleConstants.SuperAdmin);

                if (!result.Succeeded)
                {
                    var errors = string.Join(
                        ", ",
                        result.Errors.Select(e => e.Description));

                    throw new Exception(
                        $"Failed to assign SuperAdmin role: {errors}");
                }
            }
        }
    }
}
