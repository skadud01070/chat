using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using ChatServer.Services;
using ChatServer.Services.Interfaces;
using ChatServer.Repositories;
using ChatServer.Repositories.Interfaces;
using ChatServer.Models;
using ChatServer.Models.Enums;
using Serilog;
using System.Collections.Concurrent;

namespace ChatServer.WebSocket
{
    public class ChatHandler
    {
        private readonly IAuthService _authService;
        private readonly ChatRoomManager _chatRoomManager;
        private readonly IMessageRepository _messageRepository;
        private readonly IUserRepository _userRepository;
        private readonly IValidationService _validationService;

        public ChatHandler(
            IAuthService authService, 
            ChatRoomManager chatRoomManager, 
            IMessageRepository messageRepository,
            IUserRepository userRepository,
            IValidationService validationService)
        {
            _authService = authService;
            _chatRoomManager = chatRoomManager;
            _messageRepository = messageRepository;
            _userRepository = userRepository;
            _validationService = validationService;
        }

        public async Task OnDisconnected(System.Net.WebSockets.WebSocket socket)
        {
            _chatRoomManager.RemoveClient(socket);
            await Task.CompletedTask;
        }

        public async Task HandleMessageAsync(System.Net.WebSockets.WebSocket webSocket, string message)
        {
            try
            {
                var jsonDoc = JsonDocument.Parse(message);
                var root = jsonDoc.RootElement;

                if (root.TryGetProperty("type", out var typeElement))
                {
                    var type = typeElement.GetString();
                    
                    if (Enum.TryParse(type, out MessageType messageType))
                    {
                        switch (messageType)
                        {
                            case MessageType.LOGIN:
                                await HandleLoginAsync(webSocket, root);
                                break;
                            case MessageType.REGISTER:
                                await HandleRegisterAsync(webSocket, root);
                                break;
                            case MessageType.CREATE_ROOM:
                                await HandleCreateRoomAsync(webSocket, root);
                                break;
                            case MessageType.GET_ROOMS:
                                await HandleGetRoomsAsync(webSocket, root);
                                break;
                            case MessageType.JOIN_ROOM:
                                await HandleJoinRoomAsync(webSocket, root);
                                break;
                            case MessageType.SEND_MESSAGE:
                                await HandleSendMessageAsync(webSocket, root);
                                break;
                            case MessageType.GET_USERS:
                                await HandleGetUsersAsync(webSocket, root);
                                break;
                            default:
                                await SendMessageAsync(webSocket, MessageType.ERROR.ToString(), "Unknown message type");
                                break;
                        }
                    }
                    else
                    {
                         await SendMessageAsync(webSocket, MessageType.ERROR.ToString(), "Unknown message type");
                    }
                }
            }
            catch (JsonException ex)
            {
                Log.Warning(ex, "Invalid JSON format from client");
                await SendMessageAsync(webSocket, MessageType.ERROR.ToString(), "Invalid message format");
            }
            catch (WebSocketException ex)
            {
                Log.Error(ex, "WebSocket communication error");
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Unexpected error handling message");
                await SendMessageAsync(webSocket, MessageType.ERROR.ToString(), "Internal server error");
            }
        }

        private async Task HandleLoginAsync(System.Net.WebSockets.WebSocket webSocket, JsonElement root)
        {
            if (root.TryGetProperty("payload", out var payload))
            {
                var username = payload.GetProperty("username").GetString() ?? "";
                var password = payload.GetProperty("password").GetString() ?? "";

                var usernameValidation = _validationService.ValidateUsername(username);
                if (!usernameValidation.IsValid)
                {
                    await SendMessageAsync(webSocket, MessageType.ERROR.ToString(), usernameValidation.Errors[0]);
                    return;
                }

                var user = await _authService.LoginAsync(username, password);
                if (user != null)
                {
                    if (!_chatRoomManager.TryAddUser(username, webSocket, user.UserId))
                    {
                        await SendMessageAsync(webSocket, MessageType.ERROR.ToString(), "Duplicate login detected.");
                        return; 
                    }

                    var responsePayload = new { message = $"Welcome {user.Username}!", userId = user.UserId, username = user.Username };
                    await SendMessageAsync(webSocket, MessageType.LOGIN_SUCCESS.ToString(), responsePayload);
                    Log.Information("User logged in: {Username} with ID {UserId}", user.Username, user.UserId);
                }
                else
                {
                    Log.Warning("Login failed for user: {Username}", username);
                    await SendMessageAsync(webSocket, MessageType.ERROR.ToString(), "Invalid username or password");
                }
            }
        }

        private async Task HandleRegisterAsync(System.Net.WebSockets.WebSocket webSocket, JsonElement root)
        {
             if (root.TryGetProperty("payload", out var payload))
            {
                var username = payload.GetProperty("username").GetString() ?? "";
                var password = payload.GetProperty("password").GetString() ?? "";

                var usernameValidation = _validationService.ValidateUsername(username);
                if (!usernameValidation.IsValid)
                {
                    await SendMessageAsync(webSocket, MessageType.ERROR.ToString(), usernameValidation.Errors[0]);
                    return;
                }

                var passwordValidation = _validationService.ValidatePassword(password);
                if (!passwordValidation.IsValid)
                {
                    await SendMessageAsync(webSocket, MessageType.ERROR.ToString(), passwordValidation.Errors[0]);
                    return;
                }

                var user = await _authService.RegisterAsync(username, password);
                if (user != null)
                {
                    await SendMessageAsync(webSocket, MessageType.REGISTER_SUCCESS.ToString(), "Registration successful");
                    Log.Information("User registered: {Username}", user.Username);
                }
                else
                {
                    await SendMessageAsync(webSocket, MessageType.ERROR.ToString(), "Username already exists");
                }
            }
        }

        private async Task HandleCreateRoomAsync(System.Net.WebSockets.WebSocket webSocket, JsonElement root)
        {
            if (root.TryGetProperty("payload", out var payload))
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
                    Log.Information("Room created: {RoomName}", roomName);
                }
                else
                {
                    await SendMessageAsync(webSocket, MessageType.ERROR.ToString(), "Room name already exists");
                }
            }
        }

        private async Task HandleGetRoomsAsync(System.Net.WebSockets.WebSocket webSocket, JsonElement root)
        {
            var rooms = await _chatRoomManager.GetAllRoomsAsync();
            await SendMessageAsync(webSocket, MessageType.ROOMS_LIST.ToString(), rooms);
        }

        private async Task HandleGetUsersAsync(System.Net.WebSockets.WebSocket webSocket, JsonElement root)
        {
            var users = await _userRepository.GetAllUsersAsync();
            await SendMessageAsync(webSocket, MessageType.USERS_LIST.ToString(), users);
        }

        private async Task HandleJoinRoomAsync(System.Net.WebSockets.WebSocket webSocket, JsonElement root)
        {
            if (root.TryGetProperty("payload", out var payload))
            {
                var roomId = payload.GetProperty("roomId").GetInt32();
                var userId = payload.GetProperty("userId").GetInt32();

                _chatRoomManager.JoinRoom(roomId, webSocket, userId);

                await SendMessageAsync(webSocket, MessageType.JOIN_SUCCESS.ToString(), new { roomId });

                var recentMessages = await _messageRepository.GetRecentMessagesAsync(roomId);
                await SendMessageAsync(webSocket, MessageType.RECENT_MESSAGES.ToString(), recentMessages);
                
                Log.Information("User {UserId} joined room {RoomId}", userId, roomId);
            }
        }

        private async Task HandleSendMessageAsync(System.Net.WebSockets.WebSocket webSocket, JsonElement root)
        {
            if (root.TryGetProperty("payload", out var payload))
            {
                var roomId = payload.GetProperty("roomId").GetInt32();
                var userId = payload.GetProperty("userId").GetInt32();
                var content = payload.GetProperty("content").GetString() ?? "";
                var username = payload.GetProperty("username").GetString() ?? "Unknown";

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
                    Content = content,
                    SentAt = DateTime.UtcNow
                };
                await _messageRepository.SaveMessageAsync(newMessage);

                var broadcastMessage = new 
                { 
                    roomId, 
                    userId, 
                    username, 
                    content, 
                    sentAt = newMessage.SentAt 
                };
                
                var json = JsonSerializer.Serialize(new { type = MessageType.NEW_MESSAGE.ToString(), payload = broadcastMessage });
                await _chatRoomManager.BroadcastToRoomAsync(roomId, json);
                
                Log.Information("Message sent by {Username} in room {RoomId}", username, roomId);
            }
        }

        private async Task SendMessageAsync(System.Net.WebSockets.WebSocket webSocket, string type, object payload)
        {
            var response = new { type, payload };
            var json = JsonSerializer.Serialize(response);
            var buffer = Encoding.UTF8.GetBytes(json);

            if (webSocket.State == WebSocketState.Open)
            {
                await webSocket.SendAsync(
                    new ArraySegment<byte>(buffer, 0, buffer.Length),
                    WebSocketMessageType.Text,
                    true,
                    CancellationToken.None);
            }
        }
    }
}
