namespace ChatServer.Models
{
    // 사용자 정보를 담는 데이터 모델(Model) 클래스입니다.
    // DB의 Users 테이블과 1:1로 매핑됩니다.
    public class User
    {
        // 사용자의 고유 ID (Primary Key)
        public int UserId { get; set; }
        
        // 사용자 아이디 (로그인에 사용)
        public string Username { get; set; } = string.Empty;
        
        // 암호화된 비밀번호 (보안을 위해 평문이 아닌 해시값으로 저장)
        public string PasswordHash { get; set; } = string.Empty;
        
        // 가입 일시
        public DateTime CreatedAt { get; set; }
    }
}
