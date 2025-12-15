using System;

namespace ChatServer.Models
{
    // 사용자 정보를 담는 데이터 모델(Model) 클래스입니다.
    public class User
    {
        public int UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        
        // DateTime: System 네임스페이스
        public DateTime CreatedAt { get; set; }
    }
}
