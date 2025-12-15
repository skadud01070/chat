using System;

namespace ChatServer.Models
{
    // 채팅 메시지 정보를 담는 데이터 모델 클래스입니다.
    // DB의 Messages 테이블과 매핑됩니다.
    public class Message
    {
        // 메시지 고유 ID (Primary Key)
        public int MessageId { get; set; }

        // 메시지가 속한 채팅방 ID (Foreign Key)
        public int RoomId { get; set; }

        // 메시지를 보낸 사용자 ID (Foreign Key)
        public int UserId { get; set; }

        // 메시지 내용
        public string Content { get; set; } = string.Empty;

        // 메시지 전송 일시
        // DateTime: System 네임스페이스
        public DateTime SentAt { get; set; }
    }
}
