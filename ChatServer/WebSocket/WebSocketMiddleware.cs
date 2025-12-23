using System.Net.WebSockets;
using System.Text;
using System.Buffers;
using ChatServer.Utilities;
using ChatServer.Models.Options;
using Microsoft.Extensions.Options;
using Serilog;

namespace ChatServer.WebSocket
{
    // WebSocket 연결 요청을 가로채서 처리하는 미들웨어 클래스입니다.
    public class WebSocketMiddleware
    {
        private readonly RequestDelegate _next; 
        private readonly ChatServer.Models.Options.WebSocketOptions _options;

        public WebSocketMiddleware(RequestDelegate next, IOptions<ChatServer.Models.Options.WebSocketOptions> options)
        {
            _next = next;
            _options = options.Value;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            if (context.Request.Path == "/ws")
            {
                if (context.WebSockets.IsWebSocketRequest)
                {
                    using var webSocket = await context.WebSockets.AcceptWebSocketAsync();
                    Log.Information("WebSocket Connected");
                    
                    var chatHandler = context.RequestServices.GetRequiredService<ChatHandler>();
                    await HandleConnection(webSocket, chatHandler);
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

        private async Task HandleConnection(System.Net.WebSockets.WebSocket webSocket, ChatHandler chatHandler)
        {
            var bufferSize = _options.BufferSizeKB * 1024;
            // ArrayPool을 사용하여 메모리 할당 최적화
            var buffer = ArrayPool<byte>.Shared.Rent(bufferSize);
            
            try 
            {
                var receiveResult = await webSocket.ReceiveAsync(
                    new ArraySegment<byte>(buffer), CancellationToken.None);

                while (!receiveResult.CloseStatus.HasValue)
                {
                    var message = Encoding.UTF8.GetString(buffer, 0, receiveResult.Count);
                    Log.Information($"Received: {message}");

                    await chatHandler.HandleMessageAsync(webSocket, message);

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
            finally
            {
                // 사용한 버퍼 반환
                ArrayPool<byte>.Shared.Return(buffer);
                await chatHandler.OnDisconnected(webSocket);
                Log.Information("WebSocket Disconnected");
            }
        }
    }
}
