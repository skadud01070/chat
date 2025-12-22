using ChatServer.Database;
using ChatServer.Models;
using Dapper;

namespace ChatServer.Repositories
{
    // 사용자 정보에 대한 DB 작업을 전담하는 저장소(Repository) 클래스입니다.
    public class UserRepository
    {
        private readonly ConnectionFactory _connectionFactory;

        public UserRepository(ConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        // Task: System.Threading.Tasks 네임스페이스 (비동기 작업 반환 타입)
        public async Task<User?> GetByUsernameAsync(string username)
        {
            using var connection = _connectionFactory.CreateConnection();
            const string sql = "SELECT * FROM Users WHERE Username = @Username";
            
            // QuerySingleOrDefaultAsync: Dapper 네임스페이스 (확장 메서드)
            return await connection.QuerySingleOrDefaultAsync<User>(sql, new { Username = username });
        }

        public async Task<User?> GetByUserIdAsync(int userId)
        {
            using var connection = _connectionFactory.CreateConnection();
            const string sql = "SELECT * FROM Users WHERE UserId = @UserId";
            
            // ExecuteScalarAsync: Dapper 네임스페이스 (확장 메서드)
            return await connection.QuerySingleOrDefaultAsync<User>(sql, new { UserId = userId });
        }

        public async Task<int> CreateUserAsync(User user)
        {
            using var connection = _connectionFactory.CreateConnection();
            const string sql = @"
                INSERT INTO Users (Username, PasswordHash) 
                VALUES (@Username, @PasswordHash);
                SELECT last_insert_rowid();";
            
            // ExecuteScalarAsync: Dapper 네임스페이스 (확장 메서드)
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
