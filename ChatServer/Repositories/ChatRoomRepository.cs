using ChatServer.Database;
using ChatServer.Models;
using ChatServer.Repositories.Interfaces;
using Dapper;

namespace ChatServer.Repositories
{
    /// <summary>
    /// SQLite 데이터베이스에서 채팅방 정보를 관리하는 저장소 클래스입니다.
    /// </summary>
    public class ChatRoomRepository : IChatRoomRepository
    {
        private readonly ConnectionFactory _connectionFactory;

        public ChatRoomRepository(ConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        /// <summary>
        /// 모든 채팅방 목록을 조회합니다.
        /// </summary>
        public async Task<IEnumerable<ChatRoom>> GetAllRoomsAsync()
        {
            using var connection = _connectionFactory.CreateConnection();
            return await connection.QueryAsync<ChatRoom>("SELECT * FROM ChatRooms");
        }

        /// <summary>
        /// 방 이름으로 채팅방을 조회합니다.
        /// </summary>
        public async Task<ChatRoom?> GetByNameAsync(string name)
        {
            using var connection = _connectionFactory.CreateConnection();
            return await connection.QuerySingleOrDefaultAsync<ChatRoom>(
                "SELECT * FROM ChatRooms WHERE Name = @Name", new { name });
        }

        /// <summary>
        /// 방 ID로 채팅방을 조회합니다.
        /// </summary>
        public async Task<ChatRoom?> GetByRoomIdAsync(int roomId)
        {
            using var connection = _connectionFactory.CreateConnection();
            return await connection.QuerySingleOrDefaultAsync<ChatRoom>(
                "SELECT * FROM ChatRooms WHERE RoomId = @RoomId", new { roomId });
        }

        /// <summary>
        /// 새로운 채팅방을 데이터베이스에 추가합니다.
        /// </summary>
        /// <returns>생성된 방의 ID</returns>
        public async Task<int> CreateRoomAsync(ChatRoom room)
        {
            using var connection = _connectionFactory.CreateConnection();
            return await connection.ExecuteScalarAsync<int>(
                "INSERT INTO ChatRooms (Name) VALUES (@Name); SELECT last_insert_rowid();",
                room);
        }
    }
}
