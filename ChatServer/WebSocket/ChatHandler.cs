using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using ChatServer.Services;
using ChatServer.Repositories;
using ChatServer.Models;
using Serilog;
using System.Collections.Concurrent;

namespace ChatServer.WebSocket
{
    // 클라이언트로부터 받은 메시지를 분석하고 적절한 로직을 실행하는 핸들러 클래스입니다.
    // 인증, 채팅방 생성/입장, 메시지 전송 등의 요청을 처리합니다.
    public class ChatHandler
    {
        private readonly AuthService _authService;
        private readonly ChatRoomManager _chatRoomManager;
        private readonly MessageRepository _messageRepository;
        private readonly UserRepository _userRepository;
        // 접속 중인 사용자 관리 (사용자명 -> 소켓)
        private static readonly ConcurrentDictionary<string, System.Net.WebSockets.WebSocket> _connectedUsers = new();
        // 소켓에 대응하는 사용자명 관리 (소켓 -> 사용자명)
        private static readonly ConcurrentDictionary<System.Net.WebSockets.WebSocket, string> _socketToUser = new();

        // 생성자: 필요한 서비스와 리포지토리를 주입받습니다.
        public ChatHandler(
            AuthService authService, 
            ChatRoomManager chatRoomManager, 
            MessageRepository messageRepository,
            UserRepository userRepository)
        {
            _authService = authService;
            _chatRoomManager = chatRoomManager;
            _messageRepository = messageRepository;
            _userRepository = userRepository;
        }

        // WebSocket 연결이 끊어졌을 때 호출되는 함수
        public async Task OnDisconnected(System.Net.WebSockets.WebSocket socket)
        {
            if (_socketToUser.TryRemove(socket, out var username))
            {
                _connectedUsers.TryRemove(username, out _);
                Log.Information($"User logged out: {username}");
            }
            _chatRoomManager.RemoveClient(socket);
            await Task.CompletedTask;
        }

        // 메시지 처리 메인 함수
        public async Task HandleMessageAsync(System.Net.WebSockets.WebSocket webSocket, string message)
        {
            try
            {
                // 1. 받은 메시지(JSON 문자열)를 파싱합니다.
                var jsonDoc = JsonDocument.Parse(message);
                var root = jsonDoc.RootElement;

                // 2. "type" 속성을 확인하여 어떤 종류의 메시지인지 판단합니다.
                if (root.TryGetProperty("type", out var typeElement))
                {
                    var type = typeElement.GetString();
                    switch (type)
                    {
                        case "LOGIN": // 로그인 요청
                            await HandleLoginAsync(webSocket, root);
                            break;
                        case "REGISTER": // 회원가입 요청
                            await HandleRegisterAsync(webSocket, root);
                            break;
                        case "CREATE_ROOM": // 방 생성 요청
                            await HandleCreateRoomAsync(webSocket, root);
                            break;
                        case "GET_ROOMS": // 방 목록 요청
                            await HandleGetRoomsAsync(webSocket, root);
                            break;
                        case "JOIN_ROOM": // 방 입장 요청
                            await HandleJoinRoomAsync(webSocket, root);
                            break;
                        case "SEND_MESSAGE": // 메시지 전송 요청
                            await HandleSendMessageAsync(webSocket, root);
                            break;
                        case "GET_USERS": // 사용자 목록 요청
                            await HandleGetUsersAsync(webSocket, root);
                            break;
                        default: // 알 수 없는 타입
                            await SendMessageAsync(webSocket, "ERROR", "Unknown message type");
                            break;
                    }
                }
            }
            catch (JsonException)
            {
                await SendMessageAsync(webSocket, "ERROR", "Invalid JSON format");
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error handling message");
                await SendMessageAsync(webSocket, "ERROR", "Internal server error");
            }
        }

        // 로그인 요청 처리
        private async Task HandleLoginAsync(System.Net.WebSockets.WebSocket webSocket, JsonElement root)
        {
            if (root.TryGetProperty("payload", out var payload))
            {
                var username = payload.GetProperty("username").GetString();
                var password = payload.GetProperty("password").GetString();

                if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
                {
                    await SendMessageAsync(webSocket, "ERROR", "Username and password required");
                    return;
                }

                var user = await _authService.LoginAsync(username, password);
                if (user != null)
                {
                    if (_connectedUsers.ContainsKey(username))
                    {
                        // 이미 접속 중이라면 에러 메시지 전송
                        await SendMessageAsync(webSocket, "ERROR", "Duplicate login detected. You are already logged in.");
                        return; 
                    }

                    // 접속자 목록에 추가
                    _connectedUsers.TryAdd(username, webSocket);
                    _socketToUser.TryAdd(webSocket, username);

                    // 로그인 성공 시 사용자 정보(ID 포함)를 클라이언트에 전송
                    var responsePayload = new { message = $"Welcome {user.Username}!", userId = user.UserId, username = user.Username };
                    await SendMessageAsync(webSocket, "LOGIN_SUCCESS", responsePayload);
                    Log.Information($"User logged in: {user.Username}");
                }
                else
                {
                    await SendMessageAsync(webSocket, "ERROR", "Invalid username or password");
                }
            }
        }

        // 회원가입 요청 처리
        private async Task HandleRegisterAsync(System.Net.WebSockets.WebSocket webSocket, JsonElement root)
        {
             if (root.TryGetProperty("payload", out var payload))
            {
                var username = payload.GetProperty("username").GetString();
                var password = payload.GetProperty("password").GetString();

                if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
                {
                    await SendMessageAsync(webSocket, "ERROR", "Username and password required");
                    return;
                }

                var user = await _authService.RegisterAsync(username, password);
                if (user != null)
                {
                    await SendMessageAsync(webSocket, "REGISTER_SUCCESS", "Registration successful");
                    Log.Information($"User registered: {user.Username}");
                }
                else
                {
                    await SendMessageAsync(webSocket, "ERROR", "Username already exists");
                }
            }
        }

        // 방 생성 요청 처리
        private async Task HandleCreateRoomAsync(System.Net.WebSockets.WebSocket webSocket, JsonElement root)
        {
            if (root.TryGetProperty("payload", out var payload))
            {
                var roomName = payload.GetProperty("name").GetString();
                if (string.IsNullOrEmpty(roomName))
                {
                    await SendMessageAsync(webSocket, "ERROR", "Room name required");
                    return;
                }

                var room = await _chatRoomManager.CreateRoomAsync(roomName);
                if (room != null)
                {
                    // 방 생성 성공 시 방 정보 전송
                    await SendMessageAsync(webSocket, "ROOM_CREATED", room);
                }
                else
                {
                    await SendMessageAsync(webSocket, "ERROR", "Room name already exists");
                }
            }
        }

        // 방 목록 요청 처리
        private async Task HandleGetRoomsAsync(System.Net.WebSockets.WebSocket webSocket, JsonElement root)
        {
            var rooms = await _chatRoomManager.GetAllRoomsAsync();
            await SendMessageAsync(webSocket, "ROOMS_LIST", rooms);
        }

        
        private async Task HandleGetUsersAsync(System.Net.WebSockets.WebSocket webSocket, JsonElement root)
        {
            var users = await _userRepository.GetAllUsersAsync();
            await SendMessageAsync(webSocket, "USERS_LIST", users);
        }

        // 방 입장 요청 처리
        private async Task HandleJoinRoomAsync(System.Net.WebSockets.WebSocket webSocket, JsonElement root)
        {
            if (root.TryGetProperty("payload", out var payload))
            {
                // JsonElement.GetInt32: System.Text.Json 네임스페이스
                var roomId = payload.GetProperty("roomId").GetInt32();
                var userId = payload.GetProperty("userId").GetInt32();

                // 1. 메모리 상의 방에 입장 처리
                _chatRoomManager.JoinRoom(roomId, webSocket, userId);

                // 2. 입장 성공 메시지 전송
                await SendMessageAsync(webSocket, "JOIN_SUCCESS", new { roomId });

                // 3. 이전 대화 내용(최근 50개) 로드하여 전송
                var recentMessages = await _messageRepository.GetRecentMessagesAsync(roomId);
                await SendMessageAsync(webSocket, "RECENT_MESSAGES", recentMessages);
            }
        }

        // 메시지 전송 요청 처리
        private async Task HandleSendMessageAsync(System.Net.WebSockets.WebSocket webSocket, JsonElement root)
        {
            if (root.TryGetProperty("payload", out var payload))
            {
                var roomId = payload.GetProperty("roomId").GetInt32();
                var userId = payload.GetProperty("userId").GetInt32();
                var content = payload.GetProperty("content").GetString();
                var username = payload.GetProperty("username").GetString(); // 클라이언트에서 보내준다고 가정

                if (string.IsNullOrEmpty(content)) return;

                // 1. DB에 메시지 저장
                var newMessage = new Message
                {
                    RoomId = roomId,
                    UserId = userId,
                    Content = content,
                    SentAt = DateTime.UtcNow
                };
                await _messageRepository.SaveMessageAsync(newMessage);

                // 2. 같은 방에 있는 모든 사람에게 브로드캐스트
                // 보낼 데이터 형식 정의
                var broadcastMessage = new 
                { 
                    roomId, 
                    userId, 
                    username, 
                    content, 
                    sentAt = newMessage.SentAt 
                };
                
                // ChatRoomManager를 통해 전송 (JSON 직렬화 필요)
                var json = JsonSerializer.Serialize(new { type = "NEW_MESSAGE", payload = broadcastMessage });
                await _chatRoomManager.BroadcastToRoomAsync(roomId, json);
            }
        }

        // 클라이언트에게 메시지를 보내는 헬퍼 함수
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
