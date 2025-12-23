using ChatServer.Models;

namespace ChatServer.Repositories.Interfaces
{
    public interface IChatRoomRepository
    {
        Task<int> CreateRoomAsync(ChatRoom room);
        Task<ChatRoom?> GetByNameAsync(string name);
        Task<ChatRoom?> GetByRoomIdAsync(int roomId);
        Task<IEnumerable<ChatRoom>> GetAllRoomsAsync();
    }
}
