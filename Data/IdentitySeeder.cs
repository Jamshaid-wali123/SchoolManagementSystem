
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SchoolManagementSystem.Authorization;
using SchoolManagementSystem.Models;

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
                .GetRequiredService<UserManager<ApplicationUser>>();

            // All system roles
            string[] roles =
            {
                RoleConstants.SuperAdmin,
                RoleConstants.SupportAdmin,
                RoleConstants.SchoolOwner,
                RoleConstants.Principal,
                RoleConstants.VicePrincipal,
                RoleConstants.Accountant,
                RoleConstants.AdmissionOfficer,
                RoleConstants.Teacher,
                RoleConstants.ClassTeacher,
                RoleConstants.Librarian,
                RoleConstants.TransportManager,
                RoleConstants.Student,
                RoleConstants.Parent,
                RoleConstants.Receptionist
            };

            // Create roles if they do not exist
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

            // SuperAdmin account configuration
            var adminEmail = configuration[
                "InitialSuperAdmin:Email"];

            if (!string.IsNullOrWhiteSpace(adminEmail))
            {
                var adminUser = await userManager.FindByEmailAsync(
                    adminEmail.Trim());

                if (adminUser != null)
                {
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

            // Registered test users and their roles
            var userRoleMappings = new Dictionary<string, string>
            {
                {
                    "support@schoolms.com",
                    RoleConstants.SupportAdmin
                },
                {
                    "owner@schoolms.com",
                    RoleConstants.SchoolOwner
                },
                {
                    "principal@schoolms.com",
                    RoleConstants.Principal
                },
                {
                    "viceprincipal@schoolms.com",
                    RoleConstants.VicePrincipal
                },
                {
                    "accountant@schoolms.com",
                    RoleConstants.Accountant
                },
                {
                    "admission@schoolms.com",
                    RoleConstants.AdmissionOfficer
                },
                {
                    "teacher@schoolms.com",
                    RoleConstants.Teacher
                },
                {
                    "classteacher@schoolms.com",
                    RoleConstants.ClassTeacher
                },
                {
                    "librarian@schoolms.com",
                    RoleConstants.Librarian
                },
                {
                    "transport@schoolms.com",
                    RoleConstants.TransportManager
                },
                {
                    "student@schoolms.com",
                    RoleConstants.Student
                },
                {
                    "parent@schoolms.com",
                    RoleConstants.Parent
                },
                {
                    "reception@schoolms.com",
                    RoleConstants.Receptionist
                }
            };

            // Assign roles to registered users
            foreach (var mapping in userRoleMappings)
            {
                var user = await userManager.FindByEmailAsync(
                    mapping.Key);

                // Skip if account does not exist
                if (user == null)
                    continue;

                // Avoid duplicate role assignment
                if (!await userManager.IsInRoleAsync(
                    user,
                    mapping.Value))
                {
                    var result = await userManager.AddToRoleAsync(
                        user,
                        mapping.Value);

                    if (!result.Succeeded)
                    {
                        var errors = string.Join(
                            ", ",
                            result.Errors.Select(e => e.Description));

                        throw new Exception(
                            $"Failed to assign {mapping.Value} " +
                            $"to {mapping.Key}: {errors}");
                    }
                }
            }
        }
    }
}
