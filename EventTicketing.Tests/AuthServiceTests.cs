using EventTicketing.Core.Models.DTOs;
using EventTicketing.Core.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Xunit;

public class AuthServiceTests
{
	private readonly Mock<UserManager<IdentityUser>> _userManagerMock;
	private readonly Mock<RoleManager<IdentityRole>> _roleManagerMock;
	private readonly Mock<IConfiguration> _configMock;
	private readonly Mock<ILogger<AuthService>> _loggerMock;

	public AuthServiceTests()
	{
		var store = new Mock<IUserStore<IdentityUser>>();
		_userManagerMock = new Mock<UserManager<IdentityUser>>(store.Object, null, null, null, null, null, null, null, null);

		var roleStore = new Mock<IRoleStore<IdentityRole>>();
		_roleManagerMock = new Mock<RoleManager<IdentityRole>>(roleStore.Object, null, null, null, null);

		_configMock = new Mock<IConfiguration>();
		_configMock.Setup(c => c["Jwt:Key"]).Returns("VerySecretKey1234567890");
		_configMock.Setup(c => c["Jwt:Issuer"]).Returns("TestIssuer");
		_configMock.Setup(c => c["Jwt:Audience"]).Returns("TestAudience");
		_configMock.Setup(c => c["Jwt:DurationInMinutes"]).Returns("60");

		_loggerMock = new Mock<ILogger<AuthService>>();
	}
	
	[Fact]
	public async Task RegisterAsync_ShouldThrow_WhenRoleDoesNotExist()
	{
		var request = new RegisterRequest { Email = "test2@example.com", Password = "Password123!", Role = "Admin" };

		_userManagerMock.Setup(u => u.CreateAsync(It.IsAny<IdentityUser>(), It.IsAny<string>()))
						.ReturnsAsync(IdentityResult.Success);

		_roleManagerMock.Setup(r => r.RoleExistsAsync("Admin")).ReturnsAsync(false);

		var authService = new AuthService(_userManagerMock.Object, _roleManagerMock.Object, _configMock.Object, _loggerMock.Object);

		await Assert.ThrowsAsync<ApplicationException>(() => authService.RegisterAsync(request));
	}

	[Fact]
	public async Task LoginAsync_ShouldReturnToken_WhenCredentialsValid()
	{
		var request = new LoginRequest { Email = "login@example.com", Password = "Password123!" };
		var user = new IdentityUser { UserName = request.Email, Email = request.Email, Id = Guid.NewGuid().ToString() };

		_userManagerMock.Setup(u => u.FindByEmailAsync(request.Email)).ReturnsAsync(user);
		_userManagerMock.Setup(u => u.CheckPasswordAsync(user, request.Password)).ReturnsAsync(true);
		_userManagerMock.Setup(u => u.GetRolesAsync(user)).ReturnsAsync(new List<string> { "Admin" });

		var authService = new AuthService(_userManagerMock.Object, _roleManagerMock.Object, _configMock.Object, _loggerMock.Object);

		var result = await authService.LoginAsync(request);

		Assert.NotNull(result);
		Assert.NotEmpty(result.Token);
		Assert.Contains("Admin", result.Roles);
	}

	[Fact]
	public async Task LoginAsync_ShouldThrow_WhenUserNotFound()
	{
		var request = new LoginRequest { Email = "nouser@example.com", Password = "Password123!" };
		_userManagerMock.Setup(u => u.FindByEmailAsync(request.Email)).ReturnsAsync((IdentityUser)null);

		var authService = new AuthService(_userManagerMock.Object, _roleManagerMock.Object, _configMock.Object, _loggerMock.Object);

		await Assert.ThrowsAsync<UnauthorizedAccessException>(() => authService.LoginAsync(request));
	}

	[Fact]
	public async Task LoginAsync_ShouldThrow_WhenPasswordInvalid()
	{
		var request = new LoginRequest { Email = "user@example.com", Password = "WrongPassword" };
		var user = new IdentityUser { UserName = request.Email, Email = request.Email, Id = Guid.NewGuid().ToString() };

		_userManagerMock.Setup(u => u.FindByEmailAsync(request.Email)).ReturnsAsync(user);
		_userManagerMock.Setup(u => u.CheckPasswordAsync(user, request.Password)).ReturnsAsync(false);

		var authService = new AuthService(_userManagerMock.Object, _roleManagerMock.Object, _configMock.Object, _loggerMock.Object);

		await Assert.ThrowsAsync<UnauthorizedAccessException>(() => authService.LoginAsync(request));
	}
}