using ChatServer.Database;
using ChatServer.Models;
using ChatServer.Repositories.Interfaces;
using Dapper;

namespace ChatServer.Repositories
{
    /// <summary>
    /// SQLite 데이터베이스에서 사용자 정보를 관리하는 저장소 클래스입니다.
    /// </summary>
    public class UserRepository : IUserRepository
    {
        private readonly ConnectionFactory _connectionFactory;

        public UserRepository(ConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        /// <summary>
        /// 사용자 ID로 사용자를 조회합니다.
        /// </summary>
        public async Task<User?> GetByUserIdAsync(int userId)
        {
            using var connection = _connectionFactory.CreateConnection();
            return await connection.QuerySingleOrDefaultAsync<User>(
                "SELECT * FROM Users WHERE UserId = @UserId", new { UserId = userId });
        }

        /// <summary>
        /// 사용자 이름으로 사용자를 조회합니다.
        /// </summary>
        public async Task<User?> GetByUsernameAsync(string username)
        {
            using var connection = _connectionFactory.CreateConnection();
            return await connection.QuerySingleOrDefaultAsync<User>(
                "SELECT * FROM Users WHERE Username = @Username", new { Username = username });
        }

        /// <summary>
        /// 여러 사용자 ID에 해당하는 사용자 목록을 한 번에 조회합니다. (N+1 방지용)
        /// </summary>
        public async Task<IEnumerable<User>> GetUsersByIdsAsync(IEnumerable<int> userIds)
        {
            if (userIds == null || !userIds.Any()) return Enumerable.Empty<User>();
            
            using var connection = _connectionFactory.CreateConnection();
            return await connection.QueryAsync<User>(
                "SELECT * FROM Users WHERE UserId IN @UserIds", new { UserIds = userIds });
        }

        /// <summary>
        /// 새로운 사용자를 데이터베이스에 추가합니다.
        /// </summary>
        /// <returns>생성된 사용자의 ID</returns>
        public async Task<int> CreateUserAsync(User user)
        {
            using var connection = _connectionFactory.CreateConnection();
            return await connection.ExecuteScalarAsync<int>(
                "INSERT INTO Users (Username, PasswordHash) VALUES (@Username, @PasswordHash); SELECT last_insert_rowid();",
                user);
        }

        /// <summary>
        /// 모든 사용자 목록을 조회합니다.
        /// </summary>
        public async Task<IEnumerable<User>> GetAllUsersAsync()
        {
            using var connection = _connectionFactory.CreateConnection();
            return await connection.QueryAsync<User>("SELECT * FROM Users");
        }
    }
}
