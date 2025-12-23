namespace ChatServer.Models.DTOs
{
    public class RoomDto
    {
        public int RoomId { get; set; }
        public string Name { get; set; } = string.Empty;
        public int ParticipantCount { get; set; }
        public List<string> Participants { get; set; } = new();
    }
}
