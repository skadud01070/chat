using ChatServer.Database;
using ChatServer.Models;
using ChatServer.Models.DTOs;
using ChatServer.Repositories.Interfaces;
using Dapper;

namespace ChatServer.Repositories
{
    // 채팅 메시지에 대한 DB 작업을 전담하는 저장소(Repository) 클래스입니다.
    public class MessageRepository : IMessageRepository
    {
        private readonly ConnectionFactory _connectionFactory;

        public MessageRepository(ConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        // 특정 채팅방의 최근 메시지들을 조회하는 함수 (최신순 50개)
        public async Task<IEnumerable<MessageDto>> GetRecentMessagesAsync(int roomId, int count = 50)
        {
            using var connection = _connectionFactory.CreateConnection();
            // JOIN을 사용하여 보낸 사람의 이름(Username)도 함께 가져옵니다.
            const string sql = @"
                SELECT m.MessageId, m.Content, m.SentAt, u.Username 
                FROM Messages m
                JOIN Users u ON m.UserId = u.UserId
                WHERE m.RoomId = @RoomId
                ORDER BY m.SentAt DESC
                LIMIT @Count";
            
            return await connection.QueryAsync<MessageDto>(sql, new { RoomId = roomId, Count = count });
        }

        // 메시지를 저장하는 함수
        public async Task<int> SaveMessageAsync(Message message)
        {
            using var connection = _connectionFactory.CreateConnection();
            const string sql = @"
                INSERT INTO Messages (RoomId, UserId, Content) 
                VALUES (@RoomId, @UserId, @Content);
                SELECT last_insert_rowid();";
            
            return await connection.ExecuteScalarAsync<int>(sql, message);
        }
    }
}
