using ChatServer.Database;
using ChatServer.Models;
using ChatServer.Repositories.Interfaces;
using Dapper;

namespace ChatServer.Repositories
{
    // 채팅방 정보에 대한 DB 작업을 전담하는 저장소(Repository) 클래스입니다.
    public class ChatRoomRepository : IChatRoomRepository
    {
        private readonly ConnectionFactory _connectionFactory;

        public ChatRoomRepository(ConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        // 모든 채팅방 목록을 조회하는 함수
        public async Task<IEnumerable<ChatRoom>> GetAllRoomsAsync()
        {
            using var connection = _connectionFactory.CreateConnection();
            const string sql = "SELECT * FROM ChatRooms ORDER BY CreatedAt DESC";
            
            return await connection.QueryAsync<ChatRoom>(sql);
        }

        // 이름으로 채팅방을 찾는 함수
        public async Task<ChatRoom?> GetByNameAsync(string name)
        {
            using var connection = _connectionFactory.CreateConnection();
            const string sql = "SELECT * FROM ChatRooms WHERE Name = @Name";
            
            return await connection.QuerySingleOrDefaultAsync<ChatRoom>(sql, new { Name = name });
        }

        public async Task<ChatRoom?> GetByRoomIdAsync(int roomId)
        {
            using var connection = _connectionFactory.CreateConnection();
            const string sql = "SELECT * FROM ChatRooms WHERE RoomId = @RoomId";
            
            return await connection.QuerySingleOrDefaultAsync<ChatRoom>(sql, new { RoomId = roomId });
        }

        // 새로운 채팅방을 생성하는 함수
        public async Task<int> CreateRoomAsync(ChatRoom room)
        {
            using var connection = _connectionFactory.CreateConnection();
            const string sql = @"
                INSERT INTO ChatRooms (Name) 
                VALUES (@Name);
                SELECT last_insert_rowid();";
            
            return await connection.ExecuteScalarAsync<int>(sql, room);
        }
    }
}
