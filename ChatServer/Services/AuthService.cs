using ChatServer.Models;
using ChatServer.Repositories;
using BCrypt.Net;

namespace ChatServer.Services
{
    // 인증(로그인, 회원가입)과 관련된 비즈니스 로직을 처리하는 서비스 클래스입니다.
    public class AuthService
    {
        private readonly UserRepository _userRepository;

        // 생성자: 사용자 정보를 다루기 위해 UserRepository를 주입받습니다.
        public AuthService(UserRepository userRepository)
        {
            _userRepository = userRepository;
        }

        // 회원가입 처리 함수
        public async Task<User?> RegisterAsync(string username, string password)
        {
            // 1. 이미 존재하는 아이디인지 확인합니다.
            var existingUser = await _userRepository.GetByUsernameAsync(username);
            if (existingUser != null)
            {
                return null; // 이미 존재하면 실패(null 반환)
            }

            // 2. 비밀번호를 안전하게 암호화(Hashing)합니다.
            // BCrypt 알고리즘을 사용하여 복호화가 불가능한 형태로 변환합니다.
            var passwordHash = BCrypt.Net.BCrypt.HashPassword(password);
            
            // 3. 새 사용자 객체를 생성합니다.
            var newUser = new User
            {
                Username = username,
                PasswordHash = passwordHash
            };

            // 4. DB에 저장하고 생성된 ID를 받아옵니다.
            var userId = await _userRepository.CreateUserAsync(newUser);
            newUser.UserId = userId;
            
            return newUser; // 생성된 사용자 정보 반환
        }

        // 로그인 처리 함수
        public async Task<User?> LoginAsync(string username, string password)
        {
            // 1. 아이디로 사용자를 찾습니다.
            var user = await _userRepository.GetByUsernameAsync(username);
            if (user == null)
            {
                return null; // 사용자가 없으면 실패
            }

            // 2. 입력된 비밀번호와 저장된 암호화된 비밀번호가 일치하는지 확인합니다.
            // BCrypt.Verify 함수가 해시를 비교해줍니다.
            if (!BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
            {
                return null; // 비밀번호가 틀리면 실패
            }

            return user; // 로그인 성공 시 사용자 정보 반환
        }
    }
}
