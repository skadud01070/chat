using ChatServer.Models;

namespace ChatServer.Repositories.Interfaces
{
    public interface IUserRepository
    {
        Task<User?> GetByUsernameAsync(string username);
        Task<User?> GetByUserIdAsync(int userId);
        Task<int> CreateUserAsync(User user);
        Task<IEnumerable<User>> GetAllUsersAsync();
    }
}
