using EventTicketing.Core.Services;
using EventTicketing.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Serilog;
using EventTicketing.Api.Extensions;
using EventTicketing.Api.Middleware;
using EventTicketing.Infrastructure.Seed;

var builder = WebApplication.CreateBuilder(args);
var configuration = builder.Configuration;

// --------------------
// Serilog setup
// --------------------
Log.Logger = new LoggerConfiguration()
	.ReadFrom.Configuration(configuration)
	.Enrich.FromLogContext()
	.WriteTo.Console()
	.CreateLogger();

builder.Host.UseSerilog();

// --------------------
// Controllers + Swagger
// --------------------
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerWithJwt();

// --------------------
// Database (✅ Always SQL Server)
// --------------------
builder.Services.AddDbContext<ApplicationDbContext>(options =>
	options.UseSqlServer(configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<ApplicationDbContext>());

// --------------------
// Identity
// --------------------
builder.Services.AddIdentity<IdentityUser, IdentityRole>()
	.AddEntityFrameworkStores<ApplicationDbContext>()
	.AddDefaultTokenProviders();

// --------------------
// JWT Authentication
// --------------------
builder.Services.AddJwtAuthentication(configuration);

// --------------------
// Application services
// --------------------
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IEventService, EventService>();

var app = builder.Build();

// --------------------
// Database Migration + Seed
// --------------------
using (var scope = app.Services.CreateScope())
{
	var services = scope.ServiceProvider;
	var db = services.GetRequiredService<ApplicationDbContext>();
	db.Database.Migrate(); // ✅ Ensure migrations are applied
	await DatabaseSeeder.SeedAsync(services); // ✅ Seed roles, admin, etc.
}

// --------------------
// Middleware pipeline
// --------------------
app.UseSerilogRequestLogging();
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<UserInfoLoggingMiddleware>();

app.UseSwagger();
app.UseSwaggerUI();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// ✅ Optional: redirect root to Swagger
app.MapGet("/", () => Results.Redirect("/swagger"));

app.Run();
