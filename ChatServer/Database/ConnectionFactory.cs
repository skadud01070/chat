using System.Data;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;

namespace ChatServer.Database
{
    // 데이터베이스 연결을 생성해주는 공장(Factory) 클래스입니다.
    public class ConnectionFactory
    {
        private readonly string _connectionString;

        // IConfiguration: Microsoft.Extensions.Configuration 네임스페이스 (appsettings.json 값 읽기용)
        public ConnectionFactory(IConfiguration configuration)
        {
            // appsettings.json의 "ConnectionStrings:DefaultConnection" 값을 가져옴
            _connectionString = configuration.GetConnectionString("DefaultConnection") 
                                ?? "Data Source=chat.db"; // 값이 없으면 기본값 사용
        }

        // IDbConnection: System.Data 네임스페이스 (DB 연결 공통 인터페이스)
        public IDbConnection CreateConnection()
        {
            // SqliteConnection: Microsoft.Data.Sqlite 네임스페이스
            return new SqliteConnection(_connectionString);
        }
    }
}
