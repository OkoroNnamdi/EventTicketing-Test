using Microsoft.AspNetCore.Http;
using Serilog.Context;
using System;
using System.Threading.Tasks;

namespace EventTicketing.Api.Middleware
{
	public class CorrelationIdMiddleware
	{
		private const string CorrelationHeader = "X-Correlation-ID";
		private readonly RequestDelegate _next;

		public CorrelationIdMiddleware(RequestDelegate next)
		{
			_next = next;
		}

		public async Task InvokeAsync(HttpContext context)
		{
			// Get or create correlation ID
			if (!context.Request.Headers.TryGetValue(CorrelationHeader, out var correlationId))
				correlationId = Guid.NewGuid().ToString();

			context.TraceIdentifier = correlationId!;
			context.Response.Headers[CorrelationHeader] = correlationId!;

			using (LogContext.PushProperty("CorrelationId", correlationId))
			{
				await _next(context);
			}
		}
	}
}
