using EventTicketing.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EventTicketing.Api.Extensions
{
	public static class DatabaseConfigurationExtensions
	{
		public static IServiceCollection AddAppDatabase(
			this IServiceCollection services,
			IConfiguration config,
			bool useInMemory = false)
		{
			if (useInMemory)
			{
				services.AddDbContext<ApplicationDbContext>(options =>
					options.UseInMemoryDatabase("EventTicketingDb"));
			}
			else
			{
				var connStr = config.GetConnectionString("DefaultConnection");
				services.AddDbContext<ApplicationDbContext>(options =>
					options.UseSqlServer(connStr));
			}

			return services;
		}
	}
}
