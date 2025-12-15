using ChatServer.Database;
using ChatServer.Models;
using Dapper;

namespace ChatServer.Repositories
{
    // 사용자 정보에 대한 DB 작업을 전담하는 저장소(Repository) 클래스입니다.
    // Dapper 라이브러리를 사용하여 SQL을 실행합니다.
    public class UserRepository
    {
        private readonly ConnectionFactory _connectionFactory;

        // 생성자: DB 연결 공장을 주입받습니다.
        public UserRepository(ConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        // 사용자명(Username)으로 사용자 정보를 조회하는 함수
        public async Task<User?> GetByUsernameAsync(string username)
        {
            using var connection = _connectionFactory.CreateConnection();
            // @Username은 파라미터로, SQL 인젝션 공격을 방지합니다.
            const string sql = "SELECT * FROM Users WHERE Username = @Username";
            
            // QuerySingleOrDefaultAsync: 결과가 1개면 객체 반환, 없으면 null 반환
            return await connection.QuerySingleOrDefaultAsync<User>(sql, new { Username = username });
        }

        // 새로운 사용자를 생성(저장)하는 함수
        public async Task<int> CreateUserAsync(User user)
        {
            using var connection = _connectionFactory.CreateConnection();
            // INSERT 문으로 데이터를 넣고, SELECT last_insert_rowid()로 생성된 ID를 바로 가져옵니다.
            const string sql = @"
                INSERT INTO Users (Username, PasswordHash) 
                VALUES (@Username, @PasswordHash);
                SELECT last_insert_rowid();";
            
            // ExecuteScalarAsync: 쿼리 결과의 첫 번째 값(여기서는 생성된 ID)을 반환합니다.
            return await connection.ExecuteScalarAsync<int>(sql, user);
        }
    }
}
