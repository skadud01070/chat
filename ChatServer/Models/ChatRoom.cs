using System;

namespace ChatServer.Models
{
    // 채팅방 정보를 담는 데이터 모델 클래스입니다.
    // DB의 ChatRooms 테이블과 매핑됩니다.
    public class ChatRoom
    {
        // 채팅방 고유 ID (Primary Key)
        public int RoomId { get; set; }

        // 채팅방 이름 (예: "General", "Random")
        public string Name { get; set; } = string.Empty;

        // 방 생성 일시
        // DateTime: System 네임스페이스
        public DateTime CreatedAt { get; set; }
    }
}
