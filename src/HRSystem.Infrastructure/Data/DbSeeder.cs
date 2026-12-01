using HRSystem.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HRSystem.Infrastructure.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager)
    {
        // =====================================================
        // APPLY IDENTITY MIGRATIONS
        // =====================================================

        await db.Database.MigrateAsync();


        // =====================================================
        // CREATE ROLES
        // =====================================================

        string[] roles =
        {
            "SuperAdmin",
            "HRAdmin",
            "HRManager",
            "Employee"
        };

        foreach (var roleName in roles)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                var roleResult =
                    await roleManager.CreateAsync(
                        new IdentityRole(roleName));

                if (!roleResult.Succeeded)
                {
                    var errors =
                        string.Join(
                            Environment.NewLine,
                            roleResult.Errors.Select(
                                x => x.Description));

                    throw new Exception(
                        $"Could not create role {roleName}: {errors}");
                }
            }
        }


        // =====================================================
        // CREATE / UPDATE SUPER ADMIN
        // =====================================================

        const string adminEmail =
            "admin@hrsystem.local";

        const string adminPassword =
            "Admin@123";

        var admin =
            await userManager.FindByEmailAsync(
                adminEmail);

        if (admin == null)
        {
            admin =
                new ApplicationUser
                {
                    UserName =
                        adminEmail,

                    Email =
                        adminEmail,

                    EmailConfirmed =
                        true
                };

            var createResult =
                await userManager.CreateAsync(
                    admin,
                    adminPassword);

            if (!createResult.Succeeded)
            {
                var errors =
                    string.Join(
                        Environment.NewLine,
                        createResult.Errors.Select(
                            x => x.Description));

                throw new Exception(
                    $"Could not create admin user: {errors}");
            }
        }


        // =====================================================
        // ASSIGN SUPERADMIN ROLE
        // =====================================================

        if (!await userManager.IsInRoleAsync(
                admin,
                "SuperAdmin"))
        {
            var roleResult =
                await userManager.AddToRoleAsync(
                    admin,
                    "SuperAdmin");

            if (!roleResult.Succeeded)
            {
                var errors =
                    string.Join(
                        Environment.NewLine,
                        roleResult.Errors.Select(
                            x => x.Description));

                throw new Exception(
                    $"Could not assign SuperAdmin role: {errors}");
            }
        }


        // =====================================================
        // CREATE MANAGER - EMPLOYEE CODE 123
        // =====================================================

        await CreateUserAsync(
            userManager,
            "manager123@hrsystem.local",
            "Manager@123",
            123,
            "HRManager");


        await CreateUserAsync(
    userManager,
    "employee123@hrsystem.local",
    "Employee@123",
    1016,
    "Employee");

    }


    // =========================================================
    // CREATE / UPDATE IDENTITY USER
    // =========================================================

    private static async Task CreateUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string password,
        int employeeCode,
        string role)
    {
        var user =
            await userManager.FindByEmailAsync(
                email);

        // =====================================================
        // NEW USER
        // =====================================================

        if (user == null)
        {
            user =
                new ApplicationUser
                {
                    UserName =
                        email,

                    Email =
                        email,

                    EmailConfirmed =
                        true,

                    EmployeeCode =
                        employeeCode
                };

            var result =
                await userManager.CreateAsync(
                    user,
                    password);

            if (!result.Succeeded)
            {
                var errors =
                    string.Join(
                        Environment.NewLine,
                        result.Errors.Select(
                            x => x.Description));

                throw new Exception(
                    $"Cannot create user {email}: {errors}");
            }
            
        }

        // =====================================================
        // EXISTING USER
        // =====================================================

        else
        {
            bool userChanged =
                false;

            if (user.EmployeeCode !=
                employeeCode)
            {
                user.EmployeeCode =
                    employeeCode;

                userChanged =
                    true;
            }

            if (!user.EmailConfirmed)
            {
                user.EmailConfirmed =
                    true;

                userChanged =
                    true;
            }

            if (userChanged)
            {
                var updateResult =
                    await userManager.UpdateAsync(
                        user);

                if (!updateResult.Succeeded)
                {
                    var errors =
                        string.Join(
                            Environment.NewLine,
                            updateResult.Errors.Select(
                                x => x.Description));

                    throw new Exception(
                        $"Cannot update user {email}: {errors}");
                }
            }
        }


        // =====================================================
        // ASSIGN ROLE
        // =====================================================

        if (!await userManager.IsInRoleAsync(
                user,
                role))
        {
            var roleResult =
                await userManager.AddToRoleAsync(
                    user,
                    role);

            if (!roleResult.Succeeded)
            {
                var errors =
                    string.Join(
                        Environment.NewLine,
                        roleResult.Errors.Select(
                            x => x.Description));

                throw new Exception(
                    $"Cannot add user {email} to role {role}: {errors}");
            }
        }
    }
}