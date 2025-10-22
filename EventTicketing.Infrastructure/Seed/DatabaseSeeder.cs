using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System;
using System.Threading.Tasks;

namespace EventTicketing.Infrastructure.Seed
{
	public static class DatabaseSeeder
	{
		public static async Task SeedAsync(IServiceProvider serviceProvider)
		{
			using var scope = serviceProvider.CreateScope();
			var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
			var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
			var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DatabaseSeeder");

			string[] roles = new[] { "Admin", "User" };

			// ✅ Ensure roles exist
			foreach (var role in roles)
			{
				if (!await roleManager.RoleExistsAsync(role))
				{
					await roleManager.CreateAsync(new IdentityRole(role));
					logger.LogInformation($"Created role: {role}");
				}
			}

			// ✅ Create Admin user if not exists
			string adminEmail = "admin@eventticketing.com";
			string adminPassword = "Admin@123"; // 🔒 change in production

			var adminUser = await userManager.FindByEmailAsync(adminEmail);
			if (adminUser == null)
			{
				adminUser = new IdentityUser
				{
					UserName = "admin",
					Email = adminEmail,
					EmailConfirmed = true
				};

				var result = await userManager.CreateAsync(adminUser, adminPassword);
				if (result.Succeeded)
				{
					await userManager.AddToRoleAsync(adminUser, "Admin");
					logger.LogInformation($"Created Admin user: {adminEmail}");
				}
				else
				{
					foreach (var error in result.Errors)
						logger.LogError($"Error creating admin user: {error.Description}");
				}
			}

			// ✅ Optionally create a normal test user
			string userEmail = "user@eventticketing.com";
			string userPassword = "User@123";

			var normalUser = await userManager.FindByEmailAsync(userEmail);
			if (normalUser == null)
			{
				normalUser = new IdentityUser
				{
					UserName = "user",
					Email = userEmail,
					EmailConfirmed = true
				};

				var result = await userManager.CreateAsync(normalUser, userPassword);
				if (result.Succeeded)
				{
					await userManager.AddToRoleAsync(normalUser, "User");
					logger.LogInformation($"Created default user: {userEmail}");
				}
			}
		}
	}
}
