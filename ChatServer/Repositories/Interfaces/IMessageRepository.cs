using ChatServer.Models;
using ChatServer.Models.DTOs;

namespace ChatServer.Repositories.Interfaces
{
    public interface IMessageRepository
    {
        Task<int> SaveMessageAsync(Message message);
        Task<IEnumerable<MessageDto>> GetRecentMessagesAsync(int roomId, int count = 50);
    }
}
