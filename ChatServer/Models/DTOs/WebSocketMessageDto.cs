using System.Text.Json;

namespace ChatServer.Models.DTOs
{
    public class WebSocketMessageDto
    {
        public string Type { get; set; } = string.Empty;
        public JsonElement Payload { get; set; }
    }
}
