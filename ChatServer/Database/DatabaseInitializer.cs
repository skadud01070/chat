using Dapper;

namespace ChatServer.Database
{
    // 서버가 시작될 때 데이터베이스 테이블을 초기화하는 클래스입니다.
    public class DatabaseInitializer
    {
        private readonly ConnectionFactory _connectionFactory;

        // 생성자: DB 연결을 만들기 위해 ConnectionFactory를 주입받습니다.
        public DatabaseInitializer(ConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        // 초기화 작업을 수행하는 함수
        public void Initialize()
        {
            // 1. DB 연결을 생성하고 엽니다.
            using var connection = _connectionFactory.CreateConnection();
            connection.Open();

            // 2. 실행할 SQL 스크립트 파일의 경로를 찾습니다.
            // 기본적으로 실행 파일이 있는 위치의 Database/Scripts/InitialSchema.sql을 찾습니다.
            var scriptPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Database", "Scripts", "InitialSchema.sql");
            
            // 개발 환경 등에서 파일이 복사되지 않았을 경우를 대비해 소스 코드 경로에서도 찾아봅니다.
            if (!File.Exists(scriptPath))
            {
                scriptPath = Path.Combine(Directory.GetCurrentDirectory(), "Database", "Scripts", "InitialSchema.sql");
            }

            // 3. 파일이 존재하면 내용을 읽어서 실행합니다.
            if (File.Exists(scriptPath))
            {
                var sql = File.ReadAllText(scriptPath);
                // Dapper의 Execute 함수를 사용하여 SQL 명령(테이블 생성 등)을 실행합니다.
                connection.Execute(sql);
            }
        }
    }
}
