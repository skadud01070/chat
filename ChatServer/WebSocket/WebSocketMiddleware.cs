using System.Net.WebSockets;
using System.Text;
using ChatServer.Utilities;
using Serilog;

namespace ChatServer.WebSocket
{
    public class WebSocketMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ChatHandler _chatHandler;

        public WebSocketMiddleware(RequestDelegate next, ChatHandler chatHandler)
        {
            _next = next;
            _chatHandler = chatHandler;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            if (context.Request.Path == "/ws")
            {
                if (context.WebSockets.IsWebSocketRequest)
                {
                    using var webSocket = await context.WebSockets.AcceptWebSocketAsync();
                    Log.Information("WebSocket Connected");
                    await HandleConnection(webSocket);
                }
                else
                {
                    context.Response.StatusCode = StatusCodes.Status400BadRequest;
                }
            }
            else
            {
                await _next(context);
            }
        }

        private async Task HandleConnection(System.Net.WebSockets.WebSocket webSocket)
        {
            var buffer = new byte[1024 * 4];
            
            try 
            {
                var receiveResult = await webSocket.ReceiveAsync(
                    new ArraySegment<byte>(buffer), CancellationToken.None);

                while (!receiveResult.CloseStatus.HasValue)
                {
                    var message = Encoding.UTF8.GetString(buffer, 0, receiveResult.Count);
                    Log.Information($"Received: {message}");

                    await _chatHandler.HandleMessageAsync(webSocket, message);

                    receiveResult = await webSocket.ReceiveAsync(
                        new ArraySegment<byte>(buffer), CancellationToken.None);
                }

                await webSocket.CloseAsync(
                    receiveResult.CloseStatus.Value,
                    receiveResult.CloseStatusDescription,
                    CancellationToken.None);
            }
            catch (WebSocketException ex)
            {
                Log.Warning($"WebSocket error: {ex.Message}");
            }
            
            Log.Information("WebSocket Disconnected");
        }
    }
}
