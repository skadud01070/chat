using Xunit;
using Moq;
using FluentAssertions;
using ChatServer.Repositories;
using ChatServer.Models;
using ChatServer.Database;
using Microsoft.Extensions.Configuration;
using Dapper;
using System.Data;

namespace ChatServer.Tests.Repositories
{
    public class UserRepositoryTests : IDisposable
    {
        private readonly UserRepository _userRepository;
        private readonly ConnectionFactory _connectionFactory;
        private readonly IDbConnection _keepAliveConnection;

        public UserRepositoryTests()
        {
            // Cache=Shared를 사용하여 여러 연결이 동일한 인메모리 DB를 공유하도록 합니다.
            var connectionString = $"Data Source=InMemory_{Guid.NewGuid()};Mode=Memory;Cache=Shared";
            
            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string>
                {
                    ["ConnectionStrings:DefaultConnection"] = connectionString
                }!)
                .Build();

            _connectionFactory = new ConnectionFactory(config);
            _userRepository = new UserRepository(_connectionFactory);

            // DB를 유지하기 위해 하나의 연결을 열어둡니다.
            _keepAliveConnection = _connectionFactory.CreateConnection();
            _keepAliveConnection.Open();
            
            _keepAliveConnection.Execute(@"
                CREATE TABLE Users (
                    UserId INTEGER PRIMARY KEY AUTOINCREMENT,
                    Username TEXT UNIQUE NOT NULL,
                    PasswordHash TEXT NOT NULL,
                    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP
                )
            ");
        }

        [Fact]
        public async Task CreateUserAsync_Should_Create_New_User()
        {
            // Arrange
            var user = new User
            {
                Username = "testuser",
                PasswordHash = "hashedpassword"
            };

            // Act
            var userId = await _userRepository.CreateUserAsync(user);

            // Assert
            userId.Should().BeGreaterThan(0);
            var retrievedUser = await _userRepository.GetByUserIdAsync(userId);
            retrievedUser.Should().NotBeNull();
            retrievedUser!.Username.Should().Be("testuser");
        }

        [Fact]
        public async Task GetByUsernameAsync_Should_Return_User_If_Exists()
        {
            // Arrange
            var user = new User { Username = "existinguser", PasswordHash = "hash" };
            await _userRepository.CreateUserAsync(user);

            // Act
            var result = await _userRepository.GetByUsernameAsync("existinguser");

            // Assert
            result.Should().NotBeNull();
            result!.Username.Should().Be("existinguser");
        }

        public void Dispose()
        {
            _keepAliveConnection.Close();
            _keepAliveConnection.Dispose();
        }
    }
}
