using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using ChatServer.Models;
using ChatServer.Models.DTOs;
using ChatServer.Models.Options;
using ChatServer.Repositories.Interfaces;
using ChatServer.Services;
using ChatServer.Services.Interfaces;
using Microsoft.Extensions.Options;
using Serilog;

namespace ChatServer.WebSocket
{
    /// <summary>
    /// 수신된 WebSocket 메시지를 해석하고 적절한 서비스로 라우팅하는 핸들러 클래스입니다.
    /// </summary>
    public class ChatHandler
    {
        private readonly IAuthService _authService;
        private readonly ChatRoomManager _chatRoomManager;
        private readonly IMessageRepository _messageRepository;
        private readonly IUserRepository _userRepository;
        private readonly IValidationService _validationService;
        private readonly ChatOptions _options;

        public ChatHandler(
            IAuthService authService,
            ChatRoomManager chatRoomManager,
            IMessageRepository messageRepository,
            IUserRepository userRepository,
            IValidationService validationService,
            IOptions<ChatOptions> options)
        {
            _authService = authService;
            _chatRoomManager = chatRoomManager;
            _messageRepository = messageRepository;
            _userRepository = userRepository;
            _validationService = validationService;
            _options = options.Value;
        }

        /// <summary>
        /// 클라이언트로부터 받은 메시지를 JSON으로 파싱하여 처리 로직으로 전달합니다.
        /// </summary>
        public async Task HandleMessageAsync(System.Net.WebSockets.WebSocket webSocket, string message)
        {
            try
            {
                var data = JsonSerializer.Deserialize<WebSocketMessageDto>(message);
                if (data == null) return;

                switch (data.Type)
                {
                    case "LOGIN":
                        await HandleLoginAsync(webSocket, data.Payload);
                        break;
                    case "REGISTER":
                        await HandleRegisterAsync(webSocket, data.Payload);
                        break;
                    case "CREATE_ROOM":
                        await HandleCreateRoomAsync(webSocket, data.Payload);
                        break;
                    case "JOIN_ROOM":
                        await HandleJoinRoomAsync(webSocket, data.Payload);
                        break;
                    case "SEND_MESSAGE":
                        await HandleSendMessageAsync(webSocket, data.Payload);
                        break;
                    case "GET_ROOMS":
                        await HandleGetRoomsAsync(webSocket);
                        break;
                    case "GET_USERS":
                        await HandleGetUsersAsync(webSocket);
                        break;
                    default:
                        Log.Warning("Unknown message type: {Type}", data.Type);
                        break;
                }
            }
            catch (JsonException ex)
            {
                Log.Error(ex, "Failed to parse WebSocket message: {Message}", message);
                await SendMessageAsync(webSocket, MessageType.ERROR.ToString(), "Invalid message format.");
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error handling message: {Message}", message);
                await SendMessageAsync(webSocket, MessageType.ERROR.ToString(), "An internal server error occurred.");
            }
        }

        private async Task HandleLoginAsync(System.Net.WebSockets.WebSocket webSocket, JsonElement payload)
        {
            try
            {
                var username = payload.GetProperty("username").GetString() ?? "";
                var password = payload.GetProperty("password").GetString() ?? "";

                var user = await _authService.LoginAsync(username, password);
                if (user != null)
                {
                    if (!_chatRoomManager.TryAddUser(username, webSocket, user.UserId))
                    {
                        await SendMessageAsync(webSocket, MessageType.ERROR.ToString(), "이미 로그인된 사용자입니다.");
                        return;
                    }

                    await SendMessageAsync(webSocket, MessageType.LOGIN_SUCCESS.ToString(), new { userId = user.UserId, username = user.Username });
                }
                else
                {
                    await SendMessageAsync(webSocket, MessageType.ERROR.ToString(), "아이디 또는 비밀번호가 일치하지 않습니다.");
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Login error");
                await SendMessageAsync(webSocket, MessageType.ERROR.ToString(), "로그인 처리 중 오류가 발생했습니다.");
            }
        }

        private async Task HandleRegisterAsync(System.Net.WebSockets.WebSocket webSocket, JsonElement payload)
        {
            try
            {
                var username = payload.GetProperty("username").GetString() ?? "";
                var password = payload.GetProperty("password").GetString() ?? "";

                var user = await _authService.RegisterAsync(username, password);
                if (user != null)
                {
                    await SendMessageAsync(webSocket, MessageType.REGISTER_SUCCESS.ToString(), new { userId = user.UserId, username = user.Username });
                }
                else
                {
                    await SendMessageAsync(webSocket, MessageType.ERROR.ToString(), "회원가입에 실패했습니다. 이미 존재하는 아이디일 수 있습니다.");
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Registration error");
                await SendMessageAsync(webSocket, MessageType.ERROR.ToString(), "회원가입 처리 중 오류가 발생했습니다.");
            }
        }

        private async Task HandleCreateRoomAsync(System.Net.WebSockets.WebSocket webSocket, JsonElement payload)
        {
            var roomName = payload.GetProperty("name").GetString() ?? "";
            
            var validation = _validationService.ValidateRoomName(roomName);
            if (!validation.IsValid)
            {
                await SendMessageAsync(webSocket, MessageType.ERROR.ToString(), validation.Errors[0]);
                return;
            }

            var room = await _chatRoomManager.CreateRoomAsync(roomName);
            if (room != null)
            {
                await SendMessageAsync(webSocket, MessageType.ROOM_CREATED.ToString(), room);
                // 모든 클라이언트에게 방 목록 갱신을 알리기 위해 목록 재전송 가능 (여기서는 생략)
            }
            else
            {
                await SendMessageAsync(webSocket, MessageType.ERROR.ToString(), "이미 존재하는 방 이름입니다.");
            }
        }

        private async Task HandleJoinRoomAsync(System.Net.WebSockets.WebSocket webSocket, JsonElement payload)
        {
            var roomId = payload.GetProperty("roomId").GetInt32();
            var userId = payload.GetProperty("userId").GetInt32();

            _chatRoomManager.JoinRoom(roomId, webSocket, userId);
            await SendMessageAsync(webSocket, MessageType.JOIN_SUCCESS.ToString(), new { roomId });

            // 해당 방의 최근 메시지 전송
            var messages = await _messageRepository.GetRecentMessagesAsync(roomId, _options.MaxRecentMessages);
            await SendMessageAsync(webSocket, MessageType.RECENT_MESSAGES.ToString(), messages);
        }

        private async Task HandleSendMessageAsync(System.Net.WebSockets.WebSocket webSocket, JsonElement payload)
        {
            var roomId = payload.GetProperty("roomId").GetInt32();
            var userId = payload.GetProperty("userId").GetInt32();
            var username = payload.GetProperty("username").GetString() ?? "Unknown";
            var content = payload.GetProperty("content").GetString() ?? "";

            var validation = _validationService.ValidateMessage(content);
            if (!validation.IsValid)
            {
                await SendMessageAsync(webSocket, MessageType.ERROR.ToString(), validation.Errors[0]);
                return;
            }

            var newMessage = new Message
            {
                RoomId = roomId,
                UserId = userId,
                Content = content
            };

            var messageId = await _messageRepository.SaveMessageAsync(newMessage);
            if (messageId > 0)
            {
                var broadcastMessage = new 
                { 
                    roomId, 
                    userId, 
                    username, 
                    content, 
                    sentAt = newMessage.SentAt 
                };
                
                var response = new { type = MessageType.NEW_MESSAGE.ToString(), payload = broadcastMessage };
                var json = JsonSerializer.Serialize(response);
                var buffer = Encoding.UTF8.GetBytes(json);
                
                await _chatRoomManager.BroadcastToRoomAsync(roomId, buffer);
                Log.Information("Message sent by {Username} in room {RoomId}", username, roomId);
            }
        }

        private async Task HandleGetRoomsAsync(System.Net.WebSockets.WebSocket webSocket)
        {
            var rooms = await _chatRoomManager.GetAllRoomsAsync();
            await SendMessageAsync(webSocket, MessageType.ROOMS_LIST.ToString(), rooms);
        }

        private async Task HandleGetUsersAsync(System.Net.WebSockets.WebSocket webSocket)
        {
            var users = await _userRepository.GetAllUsersAsync();
            var userDtos = users.Select(u => new UserDto { UserId = u.UserId, Username = u.Username });
            await SendMessageAsync(webSocket, MessageType.USERS_LIST.ToString(), userDtos);
        }

        /// <summary>
        /// 특정 클라이언트에게 JSON 메시지를 전송합니다.
        /// </summary>
        public async Task SendMessageAsync(System.Net.WebSockets.WebSocket webSocket, string type, object payload)
        {
            if (webSocket.State != WebSocketState.Open) return;

            var response = new { type, payload };
            var json = JsonSerializer.Serialize(response);
            var buffer = Encoding.UTF8.GetBytes(json);
            var segment = new ArraySegment<byte>(buffer);

            await webSocket.SendAsync(segment, WebSocketMessageType.Text, true, CancellationToken.None);
        }

        /// <summary>
        /// 연결이 종료되었을 때 호출되어 리소스를 정리합니다.
        /// </summary>
        public async Task OnDisconnected(System.Net.WebSockets.WebSocket webSocket)
        {
            _chatRoomManager.RemoveClient(webSocket);
            await Task.CompletedTask;
        }
    }

    /// <summary>
    /// 서버에서 클라이언트로 보내는 메시지 타입을 정의합니다.
    /// </summary>
    public enum MessageType
    {
        LOGIN_SUCCESS,
        REGISTER_SUCCESS,
        ROOM_CREATED,
        ROOMS_LIST,
        USERS_LIST,
        LOGIN_USERS_LIST,
        JOIN_SUCCESS,
        NEW_MESSAGE,
        RECENT_MESSAGES,
        ERROR
    }
}
