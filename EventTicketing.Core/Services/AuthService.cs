
using EventTicketing.Core.Models.DTOs;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace EventTicketing.Core.Services
{
	public class AuthService : IAuthService
	{
		private readonly UserManager<IdentityUser> _userManager;
		private readonly RoleManager<IdentityRole> _roleManager;
		private readonly IConfiguration _configuration;
		private readonly ILogger<AuthService> _logger;

		public AuthService(
			UserManager<IdentityUser> userManager,
			RoleManager<IdentityRole> roleManager,
			IConfiguration configuration,
			ILogger<AuthService> logger)
		{
			_userManager = userManager;
			_roleManager = roleManager;
			_configuration = configuration;
			_logger = logger;
		}

		public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
		{
			try
			{
				_logger.LogInformation("Attempting to register user with email: {Email}", request.Email);

				// ✅ Create user using email as both Email and UserName
				var user = new IdentityUser
				{
					UserName = request.Email,
					Email = request.Email
				};

				var result = await _userManager.CreateAsync(user, request.Password);

				if (!result.Succeeded)
				{
					var errors = string.Join(", ", result.Errors.Select(e => e.Description));
					_logger.LogWarning("User registration failed for {Email}: {Errors}", request.Email, errors);
					throw new ApplicationException($"User registration failed: {errors}");
				}

				// ✅ Ensure the role exists before assigning
				if (!await _roleManager.RoleExistsAsync(request.Role))
				{
					_logger.LogWarning("Role '{Role}' not found when registering user {Email}", request.Role, request.Email);
					throw new ApplicationException($"Role '{request.Role}' does not exist.");
				}

				await _userManager.AddToRoleAsync(user, request.Role);

				_logger.LogInformation("User {Email} registered successfully with role {Role}", request.Email, request.Role);

				// ✅ Generate JWT token
				return await GenerateTokenAsync(user);
			}
			catch (ApplicationException ex)
			{
				_logger.LogError(ex, "Registration failed for {Email}: {Message}", request.Email, ex.Message);
				throw; // Re-throw to let controller return a proper response
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Unexpected error during registration for {Email}", request.Email);
				throw new ApplicationException("An unexpected error occurred during registration. Please try again.");
			}
		}

		public async Task<AuthResponse> LoginAsync(LoginRequest request)
		{
			try
			{
				_logger.LogInformation("Attempting login for {Email}", request.Email);

				if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
				{
					_logger.LogWarning("Login failed: Missing email or password.");
					throw new UnauthorizedAccessException("Email and password are required.");
				}

				// ✅ Find user by email
				var user = await _userManager.FindByEmailAsync(request.Email);

				if (user == null)
				{
					_logger.LogWarning("Login failed: No user found with email {Email}", request.Email);
					throw new UnauthorizedAccessException("Invalid email or password.");
				}

				// ✅ Verify password
				var isPasswordValid = await _userManager.CheckPasswordAsync(user, request.Password);
				if (!isPasswordValid)
				{
					_logger.LogWarning("Login failed: Invalid password for {Email}", request.Email);
					throw new UnauthorizedAccessException("Invalid email or password.");
				}

				_logger.LogInformation("Login successful for {Email}", request.Email);

				// ✅ Generate JWT token
				return await GenerateTokenAsync(user);
			}
			catch (UnauthorizedAccessException ex)
			{
				_logger.LogWarning(ex, "Unauthorized login attempt for {Email}", request.Email);
				throw;
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Unexpected error during login for {Email}", request.Email);
				throw new ApplicationException("An unexpected error occurred during login. Please try again.");
			}
		}


		private async Task<AuthResponse> GenerateTokenAsync(IdentityUser user)
		{
			var roles = await _userManager.GetRolesAsync(user);

			var authClaims = new List<Claim>
	{
		new Claim(ClaimTypes.NameIdentifier, user.Id),
		new Claim(ClaimTypes.Email, user.Email ?? ""),
		new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
	};

			foreach (var role in roles)
				authClaims.Add(new Claim(ClaimTypes.Role, role));

			var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]));
			var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

			var token = new JwtSecurityToken(
				issuer: _configuration["Jwt:Issuer"],
				audience: _configuration["Jwt:Audience"],
				expires: DateTime.UtcNow.AddMinutes(Convert.ToDouble(_configuration["Jwt:DurationInMinutes"] ?? "60")),
				claims: authClaims,
				signingCredentials: creds
			);

			return new AuthResponse
			{
				Token = new JwtSecurityTokenHandler().WriteToken(token),
				Expiration = token.ValidTo,
				Email = user.Email,
				Roles = roles.ToList()
			};
		}


	}
}
