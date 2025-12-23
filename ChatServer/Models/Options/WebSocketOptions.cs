namespace ChatServer.Models.Options
{
    public class WebSocketOptions
    {
        public int KeepAliveIntervalSeconds { get; set; } = 120;
        public int BufferSizeKB { get; set; } = 4;
    }
}
