using Xunit;
using Moq;
using FluentAssertions;
using ChatServer.Services;
using ChatServer.Repositories.Interfaces;
using ChatServer.Services.Interfaces;
using ChatServer.Models;

namespace ChatServer.Tests.Services
{
    public class AuthServiceTests
    {
        private readonly Mock<IUserRepository> _mockUserRepository;
        private readonly Mock<IValidationService> _mockValidationService;
        private readonly AuthService _authService;

        public AuthServiceTests()
        {
            _mockUserRepository = new Mock<IUserRepository>();
            _mockValidationService = new Mock<IValidationService>();
            _authService = new AuthService(
                _mockUserRepository.Object,
                _mockValidationService.Object
            );
        }

        [Fact]
        public async Task LoginAsync_Should_Return_User_With_Correct_Credentials()
        {
            // Arrange
            var username = "testuser";
            var password = "password123";
            var hashedPassword = BCrypt.Net.BCrypt.HashPassword(password);
            var user = new User
            {
                UserId = 1,
                Username = username,
                PasswordHash = hashedPassword
            };

            _mockValidationService.Setup(v => v.ValidateUsername(username))
                .Returns(new ValidationResult { IsValid = true });
            _mockValidationService.Setup(v => v.ValidatePassword(password))
                .Returns(new ValidationResult { IsValid = true });

            _mockUserRepository
                .Setup(r => r.GetByUsernameAsync(username))
                .ReturnsAsync(user);

            // Act
            var result = await _authService.LoginAsync(username, password);

            // Assert
            result.Should().NotBeNull();
            result!.Username.Should().Be(username);
        }

        [Fact]
        public async Task LoginAsync_Should_Return_Null_With_Incorrect_Password()
        {
            // Arrange
            var username = "testuser";
            var correctPassword = "password123";
            var wrongPassword = "wrongpassword";
            var hashedPassword = BCrypt.Net.BCrypt.HashPassword(correctPassword);
            var user = new User
            {
                UserId = 1,
                Username = username,
                PasswordHash = hashedPassword
            };

            _mockValidationService.Setup(v => v.ValidateUsername(username))
                .Returns(new ValidationResult { IsValid = true });
            _mockValidationService.Setup(v => v.ValidatePassword(wrongPassword))
                .Returns(new ValidationResult { IsValid = true });

            _mockUserRepository
                .Setup(r => r.GetByUsernameAsync(username))
                .ReturnsAsync(user);

            // Act
            var result = await _authService.LoginAsync(username, wrongPassword);

            // Assert
            result.Should().BeNull();
        }
    }
}
