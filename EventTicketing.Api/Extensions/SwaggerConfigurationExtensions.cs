using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi.Models;

namespace EventTicketing.Api.Extensions
{
	public static class SwaggerConfigurationExtensions
	{
		public static IServiceCollection AddSwaggerWithJwt(this IServiceCollection services)
		{
			services.AddSwaggerGen(c =>
			{
				c.SwaggerDoc("v1", new OpenApiInfo { Title = "Event Ticketing API", Version = "v1" });

				var securityScheme = new OpenApiSecurityScheme
				{
					Name = "Authorization",
					Type = SecuritySchemeType.Http,
					Scheme = "bearer",
					BearerFormat = "JWT",
					In = ParameterLocation.Header,
					Description = "Enter JWT token in the format: Bearer {token}",
					Reference = new OpenApiReference
					{
						Type = ReferenceType.SecurityScheme,
						Id = "Bearer"
					}
				};

				c.AddSecurityDefinition("Bearer", securityScheme);
				c.AddSecurityRequirement(new OpenApiSecurityRequirement
				{
					{ securityScheme, new string[] { } }
				});
			});

			return services;
		}
	}
}
