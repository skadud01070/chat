using System.Text.RegularExpressions;
using ChatServer.Services.Interfaces;

namespace ChatServer.Services
{
    public class ValidationService : IValidationService
    {
        public ValidationResult ValidateUsername(string username)
        {
            var result = new ValidationResult { IsValid = true };

            if (string.IsNullOrWhiteSpace(username))
            {
                result.IsValid = false;
                result.Errors.Add("Username is required");
            }
            else if (username.Length < 3)
            {
                result.IsValid = false;
                result.Errors.Add("Username must be at least 3 characters");
            }
            else if (username.Length > 20)
            {
                result.IsValid = false;
                result.Errors.Add("Username must be at most 20 characters");
            }
            else if (!Regex.IsMatch(username, @"^[a-zA-Z0-9_]+$"))
            {
                result.IsValid = false;
                result.Errors.Add("Username can only contain letters, numbers, and underscores");
            }

            return result;
        }

        public ValidationResult ValidatePassword(string password)
        {
            var result = new ValidationResult { IsValid = true };

            if (string.IsNullOrWhiteSpace(password))
            {
                result.IsValid = false;
                result.Errors.Add("Password is required");
            }
            else if (password.Length < 6)
            {
                result.IsValid = false;
                result.Errors.Add("Password must be at least 6 characters");
            }
            else if (password.Length > 50)
            {
                result.IsValid = false;
                result.Errors.Add("Password must be at most 50 characters");
            }

            return result;
        }

        public ValidationResult ValidateRoomName(string name)
        {
            var result = new ValidationResult { IsValid = true };

            if (string.IsNullOrWhiteSpace(name))
            {
                result.IsValid = false;
                result.Errors.Add("Room name is required");
            }
            else if (name.Length > 50)
            {
                result.IsValid = false;
                result.Errors.Add("Room name must be at most 50 characters");
            }

            return result;
        }

        public ValidationResult ValidateMessage(string message)
        {
            var result = new ValidationResult { IsValid = true };

            if (string.IsNullOrWhiteSpace(message))
            {
                result.IsValid = false;
                result.Errors.Add("Message is required");
            }
            else if (message.Length > 500)
            {
                result.IsValid = false;
                result.Errors.Add("Message must be at most 500 characters");
            }

            return result;
        }
    }
}
