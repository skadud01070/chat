using System.Collections.Generic;

namespace ChatServer.Services.Interfaces
{
    public interface IValidationService
    {
        ValidationResult ValidateUsername(string username);
        ValidationResult ValidatePassword(string password);
        ValidationResult ValidateRoomName(string name);
        ValidationResult ValidateMessage(string message);
    }

    public class ValidationResult
    {
        public bool IsValid { get; set; }
        public List<string> Errors { get; set; } = new();

        public static ValidationResult Success() => new ValidationResult { IsValid = true };
        public static ValidationResult Fail(string error) => new ValidationResult 
        { 
            IsValid = false, 
            Errors = new List<string> { error } 
        };
    }
}
