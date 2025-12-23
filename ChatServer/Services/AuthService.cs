using ChatServer.Models;
using ChatServer.Repositories.Interfaces;
using ChatServer.Services.Interfaces;
using BCrypt.Net;

namespace ChatServer.Services
{
    // 인증(로그인, 회원가입)과 관련된 비즈니스 로직을 처리하는 서비스 클래스입니다.
    public class AuthService : IAuthService
    {
        private readonly IUserRepository _userRepository;
        private readonly IValidationService _validationService;

        public AuthService(IUserRepository userRepository, IValidationService validationService)
        {
            _userRepository = userRepository;
            _validationService = validationService;
        }

        public async Task<User?> RegisterAsync(string username, string password)
        {
            var usernameValidation = _validationService.ValidateUsername(username);
            if (!usernameValidation.IsValid) return null;

            var passwordValidation = _validationService.ValidatePassword(password);
            if (!passwordValidation.IsValid) return null;

            var existingUser = await _userRepository.GetByUsernameAsync(username);
            if (existingUser != null)
            {
                return null;
            }

            // BCrypt: BCrypt.Net 네임스페이스 (패키지: BCrypt.Net-Next)
            var passwordHash = BCrypt.Net.BCrypt.HashPassword(password);
            
            var newUser = new User
            {
                Username = username,
                PasswordHash = passwordHash
            };

            var userId = await _userRepository.CreateUserAsync(newUser);
            newUser.UserId = userId;
            
            return newUser;
        }

        public async Task<User?> LoginAsync(string username, string password)
        {
            var usernameValidation = _validationService.ValidateUsername(username);
            if (!usernameValidation.IsValid) return null;

            var passwordValidation = _validationService.ValidatePassword(password);
            if (!passwordValidation.IsValid) return null;

            var user = await _userRepository.GetByUsernameAsync(username);
            if (user == null)
            {
                return null;
            }

            // BCrypt.Verify: BCrypt.Net 네임스페이스
            if (!BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
            {
                return null;
            }

            return user;
        }
    }
}
