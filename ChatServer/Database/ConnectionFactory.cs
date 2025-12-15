using System.Data;
using Microsoft.Data.Sqlite;

namespace ChatServer.Database
{
    // 데이터베이스 연결을 생성해주는 공장(Factory) 클래스입니다.
    // 필요할 때마다 이 클래스를 통해 DB 연결 객체를 얻습니다.
    public class ConnectionFactory
    {
        private readonly string _connectionString;

        // 생성자: 설정 파일(appsettings.json 등)에서 연결 문자열을 가져옵니다.
        public ConnectionFactory(IConfiguration configuration)
        {
            // "DefaultConnection"이라는 이름의 설정을 찾고, 없으면 기본값("Data Source=chat.db")을 사용합니다.
            _connectionString = configuration.GetConnectionString("DefaultConnection") 
                                ?? "Data Source=chat.db";
        }

        // 실제 DB 연결 객체(IDbConnection)를 만들어서 반환하는 함수
        public IDbConnection CreateConnection()
        {
            // SQLite용 연결 객체를 생성하여 반환합니다.
            return new SqliteConnection(_connectionString);
        }
    }
}
