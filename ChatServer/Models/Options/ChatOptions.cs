namespace ChatServer.Models.Options
{
    public class ChatOptions
    {
        public int MaxRecentMessages { get; set; } = 50;
        public int MaxMessageLength { get; set; } = 500;
        public int MaxRoomNameLength { get; set; } = 50;
    }
}
