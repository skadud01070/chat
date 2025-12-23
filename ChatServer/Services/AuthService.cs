using ChatServer.Models;
using ChatServer.Repositories.Interfaces;
using ChatServer.Services.Interfaces;
using Serilog;

namespace ChatServer.Services
{
    /// <summary>
    /// 사용자 인증(로그인, 회원가입) 비즈니스 로직을 처리하는 서비스 클래스입니다.
    /// </summary>
    public class AuthService : IAuthService
    {
        private readonly IUserRepository _userRepository;
        private readonly IValidationService _validationService;

        public AuthService(IUserRepository userRepository, IValidationService validationService)
        {
            _userRepository = userRepository;
            _validationService = validationService;
        }

        /// <summary>
        /// 사용자 로그인을 처리합니다.
        /// </summary>
        /// <param name="username">사용자 이름</param>
        /// <param name="password">비밀번호 (평문)</param>
        /// <returns>로그인 성공 시 User 객체, 실패 시 null</returns>
        public async Task<User?> LoginAsync(string username, string password)
        {
            // 입력값 검증
            var usernameValidation = _validationService.ValidateUsername(username);
            if (!usernameValidation.IsValid) return null;

            var passwordValidation = _validationService.ValidatePassword(password);
            if (!passwordValidation.IsValid) return null;

            var user = await _userRepository.GetByUsernameAsync(username);
            if (user == null)
            {
                Log.Warning("Login failed: User {Username} not found", username);
                return null;
            }

            // 비밀번호 해시 비교 (BCrypt 사용)
            if (!BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
            {
                Log.Warning("Login failed: Incorrect password for user {Username}", username);
                return null;
            }

            Log.Information("User {Username} logged in successfully", username);
            return user;
        }

        /// <summary>
        /// 새로운 사용자를 등록합니다.
        /// </summary>
        /// <param name="username">사용자 이름</param>
        /// <param name="password">비밀번호 (평문)</param>
        /// <returns>등록 성공 시 생성된 User 객체, 실패 시 null</returns>
        public async Task<User?> RegisterAsync(string username, string password)
        {
            // 입력값 검증
            var usernameValidation = _validationService.ValidateUsername(username);
            if (!usernameValidation.IsValid) return null;

            var passwordValidation = _validationService.ValidatePassword(password);
            if (!passwordValidation.IsValid) return null;

            var existingUser = await _userRepository.GetByUsernameAsync(username);
            if (existingUser != null)
            {
                Log.Warning("Registration failed: Username {Username} already exists", username);
                return null;
            }

            // 비밀번호 해싱 후 저장
            var hashedPassword = BCrypt.Net.BCrypt.HashPassword(password);
            var newUser = new User
            {
                Username = username,
                PasswordHash = hashedPassword
            };

            var userId = await _userRepository.CreateUserAsync(newUser);
            newUser.UserId = userId;

            Log.Information("User {Username} registered successfully with ID {UserId}", username, userId);
            return newUser;
        }
    }
}
