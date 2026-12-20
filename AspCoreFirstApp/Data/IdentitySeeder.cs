using AspCoreFirstApp.Models;
using Microsoft.AspNetCore.Identity;

namespace AspCoreFirstApp.Data;

public static class IdentitySeeder
{
    // Crée les rôles et le compte administrateur s'ils n'existent pas
    public static async Task SeedAsync(IServiceProvider services, IConfiguration config, ILogger logger)
    {
        using var scope = services.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var role in new[] { "Admin", "Customer" })
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        var email = config["Admin:Email"];
        var password = config["Admin:Password"];   // User Secrets ou variable d'environnement Admin__Password

        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            logger.LogWarning("Admin:Email ou Admin:Password n'est pas configuré, le compte administrateur n'est pas créé.");
            return;
        }

        var admin = await userManager.FindByNameAsync(email);
        if (admin == null)
        {
            admin = new ApplicationUser { UserName = email, Email = email, City = "Tunis" };
            var result = await userManager.CreateAsync(admin, password);
            if (!result.Succeeded)
            {
                logger.LogError("Compte administrateur non créé : {Errors}",
                    string.Join(" ", result.Errors.Select(e => e.Description)));
                return;
            }
            await userManager.AddToRoleAsync(admin, "Admin");
        }
    }
}
