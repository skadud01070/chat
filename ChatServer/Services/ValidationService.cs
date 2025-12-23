using ChatServer.Services.Interfaces;
using System.Text.RegularExpressions;

namespace ChatServer.Services
{
    /// <summary>
    /// 사용자 입력값(아이디, 비밀번호, 방 이름 등)의 유효성을 검사하는 서비스입니다.
    /// </summary>
    public class ValidationService : IValidationService
    {
        /// <summary>
        /// 사용자 아이디 유효성을 검사합니다. (3-20자, 영문/숫자/언더스코어)
        /// </summary>
        public ValidationResult ValidateUsername(string username)
        {
            if (string.IsNullOrWhiteSpace(username))
                return ValidationResult.Fail("아이디를 입력해주세요.");

            if (username.Length < 3 || username.Length > 20)
                return ValidationResult.Fail("아이디는 3자 이상 20자 이하로 입력해주세요.");

            if (!Regex.IsMatch(username, "^[a-zA-Z0-9_]+$"))
                return ValidationResult.Fail("아이디는 영문, 숫자, 언더스코어(_)만 사용할 수 있습니다.");

            return ValidationResult.Success();
        }

        /// <summary>
        /// 비밀번호 유효성을 검사합니다. (6-50자)
        /// </summary>
        public ValidationResult ValidatePassword(string password)
        {
            if (string.IsNullOrWhiteSpace(password))
                return ValidationResult.Fail("비밀번호를 입력해주세요.");

            if (password.Length < 6 || password.Length > 50)
                return ValidationResult.Fail("비밀번호는 6자 이상 50자 이하로 입력해주세요.");

            return ValidationResult.Success();
        }

        /// <summary>
        /// 채팅방 이름 유효성을 검사합니다. (2-30자)
        /// </summary>
        public ValidationResult ValidateRoomName(string roomName)
        {
            if (string.IsNullOrWhiteSpace(roomName))
                return ValidationResult.Fail("방 이름을 입력해주세요.");

            if (roomName.Length < 2 || roomName.Length > 30)
                return ValidationResult.Fail("방 이름은 2자 이상 30자 이하로 입력해주세요.");

            return ValidationResult.Success();
        }

        /// <summary>
        /// 채팅 메시지 유효성을 검사합니다. (비어있지 않음, 최대 500자)
        /// </summary>
        public ValidationResult ValidateMessage(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
                return ValidationResult.Fail("메시지를 입력해주세요.");

            if (message.Length > 500)
                return ValidationResult.Fail("메시지는 500자 이내로 입력해주세요.");

            return ValidationResult.Success();
        }
    }
}
