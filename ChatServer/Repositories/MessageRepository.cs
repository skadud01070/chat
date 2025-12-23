using ChatServer.Database;
using ChatServer.Models;
using ChatServer.Models.Options;
using ChatServer.Repositories.Interfaces;
using Dapper;
using Microsoft.Extensions.Options;

namespace ChatServer.Repositories
{
    /// <summary>
    /// SQLite 데이터베이스에서 채팅 메시지를 관리하는 저장소 클래스입니다.
    /// </summary>
    public class MessageRepository : IMessageRepository
    {
        private readonly ConnectionFactory _connectionFactory;

        public MessageRepository(ConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        /// <summary>
        /// 새로운 메시지를 데이터베이스에 저장합니다.
        /// </summary>
        /// <returns>저장된 메시지의 ID</returns>
        public async Task<int> SaveMessageAsync(Message message)
        {
            using var connection = _connectionFactory.CreateConnection();
            return await connection.ExecuteScalarAsync<int>(
                "INSERT INTO Messages (RoomId, UserId, Content, SentAt) VALUES (@RoomId, @UserId, @Content, @SentAt); SELECT last_insert_rowid();",
                message);
        }

        /// <summary>
        /// 특정 채팅방의 최근 메시지 목록을 조회합니다.
        /// </summary>
        /// <param name="roomId">방 ID</param>
        /// <param name="limit">조회할 최대 메시지 수</param>
        public async Task<IEnumerable<object>> GetRecentMessagesAsync(int roomId, int limit)
        {
            using var connection = _connectionFactory.CreateConnection();
            // 사용자 이름과 함께 메시지 조회
            return await connection.QueryAsync<object>(
                @"SELECT m.Content, m.SentAt, u.Username 
                  FROM Messages m 
                  JOIN Users u ON m.UserId = u.UserId 
                  WHERE m.RoomId = @RoomId 
                  ORDER BY m.SentAt DESC 
                  LIMIT @Limit",
                new { RoomId = roomId, Limit = limit });
        }
    }
}
