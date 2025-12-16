using Serilog;
using Dapper;

namespace ChatServer.Database
{
    // 서버가 시작될 때 데이터베이스 테이블을 초기화하는 클래스입니다.
    public class DatabaseInitializer
    {
        private readonly ConnectionFactory _connectionFactory;

        public DatabaseInitializer(ConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public void Initialize()
        {
            using var connection = _connectionFactory.CreateConnection();
            connection.Open();

            // Path, AppDomain: System.IO 및 System 네임스페이스 (ImplicitUsings로 자동 포함)
            var scriptPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Database", "Scripts", "InitialSchema.sql");
            
            // File, Directory: System.IO 네임스페이스 (ImplicitUsings로 자동 포함)
            if (!File.Exists(scriptPath))
            {
                scriptPath = Path.Combine(Directory.GetCurrentDirectory(), "Database", "Scripts", "InitialSchema.sql");
            }

            if (File.Exists(scriptPath))
            {
                var sql = File.ReadAllText(scriptPath);
                // Execute: Dapper 네임스페이스 (IDbConnection의 확장 메서드)
                connection.Execute(sql);
            }
        }
    }
}
