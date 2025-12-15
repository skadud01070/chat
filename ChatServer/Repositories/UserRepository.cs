using ChatServer.Database;
using ChatServer.Models;
using Dapper;

namespace ChatServer.Repositories
{
    public class UserRepository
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

        public async Task<int> CreateUserAsync(User user)
        {
            using var connection = _connectionFactory.CreateConnection();
            const string sql = @"
                INSERT INTO Users (Username, PasswordHash) 
                VALUES (@Username, @PasswordHash);
                SELECT last_insert_rowid();";
            return await connection.ExecuteScalarAsync<int>(sql, user);
        }
    }
}
