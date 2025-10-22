using Microsoft.AspNetCore.Http;
using Serilog.Context;
using System.Linq;
using System.Threading.Tasks;

namespace EventTicketing.Api.Middleware
{
	public class UserInfoLoggingMiddleware
	{
		private readonly RequestDelegate _next;

		public UserInfoLoggingMiddleware(RequestDelegate next)
		{
			_next = next;
		}

		public async Task InvokeAsync(HttpContext context)
		{
			var userId = context.User?.Claims?.FirstOrDefault(c => c.Type == "sub" || c.Type == "nameid")?.Value;
			var username = context.User?.Identity?.Name;

			using (LogContext.PushProperty("UserId", userId ?? "Anonymous"))
			using (LogContext.PushProperty("Username", username ?? "Anonymous"))
			{
				await _next(context);
			}
		}
	}
}
