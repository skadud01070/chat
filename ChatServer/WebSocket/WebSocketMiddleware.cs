using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using System.Net.WebSockets;
using System.Text;
using ChatServer.Utilities;
using Serilog;

namespace ChatServer.WebSocket
{
    // WebSocket 연결 요청을 가로채서 처리하는 미들웨어 클래스입니다.
    public class WebSocketMiddleware
    {
        // RequestDelegate, HttpContext: Microsoft.AspNetCore.Http 네임스페이스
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
                // WebSockets: Microsoft.AspNetCore.Http 네임스페이스
                if (context.WebSockets.IsWebSocketRequest)
                {
                    using var webSocket = await context.WebSockets.AcceptWebSocketAsync();
                    Log.Information("WebSocket Connected");
                    
                    await HandleConnection(webSocket);
                }
                else
                {
                    // StatusCodes: Microsoft.AspNetCore.Http 네임스페이스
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
                // ArraySegment: System 네임스페이스
                // CancellationToken: System.Threading 네임스페이스
                var receiveResult = await webSocket.ReceiveAsync(
                    new ArraySegment<byte>(buffer), CancellationToken.None);

                while (!receiveResult.CloseStatus.HasValue)
                {
                    // Encoding: System.Text 네임스페이스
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
            catch (WebSocketException ex) // WebSocketException: System.Net.WebSockets 네임스페이스
            {
                Log.Warning($"WebSocket error: {ex.Message}");
            }
            finally
            {
                // 연결이 종료되면 ChatHandler에게 알림 (방 퇴장 처리 등)
                await _chatHandler.OnDisconnected(webSocket);
                Log.Information("WebSocket Disconnected");
            }
        }
    }
}
