using System.Data;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;

namespace ChatServer.Database
{
    // 데이터베이스 연결을 생성해주는 공장(Factory) 클래스입니다.
    public class ConnectionFactory
    {
        private readonly string _connectionString;

        // IConfiguration: Microsoft.Extensions.Configuration 네임스페이스
        // 설정 파일(appsettings.json 등)의 값을 읽어오는 인터페이스입니다.
        public ConnectionFactory(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection") 
                                ?? "Data Source=chat.db";
        }

        // IDbConnection: System.Data 네임스페이스 (DB 연결 공통 인터페이스)
        public IDbConnection CreateConnection()
        {
            // SqliteConnection: Microsoft.Data.Sqlite 네임스페이스 (SQLite 전용 구현체)
            return new SqliteConnection(_connectionString);
        }
    }
}
