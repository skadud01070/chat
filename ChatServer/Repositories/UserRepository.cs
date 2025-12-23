using ChatServer.Database;
using ChatServer.Models;
using ChatServer.Repositories.Interfaces;
using Dapper;

namespace ChatServer.Repositories
{
    // 사용자 정보에 대한 DB 작업을 전담하는 저장소(Repository) 클래스입니다.
    public class UserRepository : IUserRepository
    {
        private readonly ConnectionFactory _connectionFactory;

        public UserRepository(ConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public async Task<User?> GetByUsernameAsync(string username)
        {
            using var connection = _connectionFactory.CreateConnection();
            const string sql = "SELECT * FROM Users WHERE Username = @Username";
            
            return await connection.QuerySingleOrDefaultAsync<User>(sql, new { Username = username });
        }

        public async Task<User?> GetByUserIdAsync(int userId)
        {
            using var connection = _connectionFactory.CreateConnection();
            const string sql = "SELECT * FROM Users WHERE UserId = @UserId";
            
            return await connection.QuerySingleOrDefaultAsync<User>(sql, new { UserId = userId });
        }

        public async Task<int> CreateUserAsync(User user)
        {
            using var connection = _connectionFactory.CreateConnection();
            const string sql = @"
                INSERT INTO Users (Username, PasswordHash) 
                VALUES (@Username, @PasswordHash);
                SELECT last_insert_rowid();";
            
            return await connection.ExecuteScalarAsync<int>(sql, user);
        }

        public async Task<IEnumerable<User>> GetAllUsersAsync()
        {
            using var connection = _connectionFactory.CreateConnection();
            const string sql = "SELECT * FROM Users";

            return await connection.QueryAsync<User>(sql);
        }
    }
}
