using System.Collections.Concurrent;
using System.Net.WebSockets;
using ChatServer.Models;
using ChatServer.Models.DTOs;
using ChatServer.Repositories.Interfaces;
using Serilog;
using Microsoft.Extensions.DependencyInjection;

namespace ChatServer.Services
{
    // 메모리 상에서 활성 채팅방과 접속자들을 관리하는 서비스 클래스입니다.
    public class ChatRoomManager
    {
        private readonly IServiceScopeFactory _scopeFactory;

        // 메모리 상에 로드된 채팅방 목록 (Key: RoomId, Value: ChatRoom)
        private readonly ConcurrentDictionary<int, ChatRoom> _activeRooms = new();

        // 각 채팅방에 접속해 있는 WebSocket 연결 목록 (Key: RoomId, Value: List of WebSockets)
        // System.Net.WebSockets.WebSocket으로 명시하여 네임스페이스 충돌 방지
        private readonly ConcurrentDictionary<int, List<System.Net.WebSockets.WebSocket>> _roomConnections = new();

        // WebSocket 연결이 어떤 사용자인지 매핑 (Key: WebSocket, Value: UserId)
        private readonly ConcurrentDictionary<System.Net.WebSockets.WebSocket, int> _socketUsers = new();

        // 접속 중인 사용자 관리 (Key: Username, Value: WebSocket)
        private readonly ConcurrentDictionary<string, System.Net.WebSockets.WebSocket> _connectedUsers = new();

        public ChatRoomManager(IServiceScopeFactory scopeFactory)
        {
            _scopeFactory = scopeFactory;
        }

        public bool TryAddUser(string username, System.Net.WebSockets.WebSocket socket, int userId)
        {
            if (_connectedUsers.TryAdd(username, socket))
            {
                _socketUsers.TryAdd(socket, userId);
                return true;
            }
            return false;
        }

        public bool IsUserConnected(string username)
        {
            return _connectedUsers.ContainsKey(username);
        }

        public string? GetUsername(System.Net.WebSockets.WebSocket socket)
        {
            // 이 부분은 _socketUsers와 별개로 Username 매핑이 필요할 수 있음.
            // 일단 _connectedUsers를 뒤져서 찾거나, 별도의 역매핑을 추가.
            return _connectedUsers.FirstOrDefault(x => x.Value == socket).Key;
        }

        // 초기화: DB에 있는 모든 방을 메모리에 로드합니다.
        public async Task LoadRoomsAsync()
        {
            using (var scope = _scopeFactory.CreateScope())
            {
                var chatRoomRepository = scope.ServiceProvider.GetRequiredService<IChatRoomRepository>();
                var rooms = await chatRoomRepository.GetAllRoomsAsync();
                foreach (var room in rooms)
                {
                    _activeRooms.TryAdd(room.RoomId, room);
                    _roomConnections.TryAdd(room.RoomId, new List<System.Net.WebSockets.WebSocket>());
                }
                Log.Information($"Loaded {_activeRooms.Count} chat rooms from database.");
            }
        }

        // 새로운 방을 생성하고 메모리에 추가합니다.
        public async Task<RoomDto?> CreateRoomAsync(string name)
        {
            using (var scope = _scopeFactory.CreateScope())
            {
                var chatRoomRepository = scope.ServiceProvider.GetRequiredService<IChatRoomRepository>();
                
                var existingRoom = await chatRoomRepository.GetByNameAsync(name);
                if (existingRoom != null)
                {
                    return null;
                }

                var newRoom = new ChatRoom { Name = name };
                var roomId = await chatRoomRepository.CreateRoomAsync(newRoom);
                newRoom.RoomId = roomId;

                _activeRooms.TryAdd(roomId, newRoom);
                _roomConnections.TryAdd(roomId, new List<System.Net.WebSockets.WebSocket>());
                
                Log.Information($"Created new chat room: {name} (ID: {roomId})");
                
                return new RoomDto 
                { 
                    RoomId = newRoom.RoomId, 
                    Name = newRoom.Name, 
                    ParticipantCount = 0,
                    Participants = new List<string>()
                };
            }
        }

        // 모든 방 목록을 반환합니다.
        public IEnumerable<ChatRoom> GetAllRooms()
        {
            return _activeRooms.Values;
        }
        
        
        public async Task<IEnumerable<RoomDto>> GetAllRoomsAsync()
        {
            using (var scope = _scopeFactory.CreateScope())
            {
                var userRepository = scope.ServiceProvider.GetRequiredService<IUserRepository>();
                
                var roomsWithParticipants = new List<RoomDto>();

                foreach (var room in _activeRooms.Values)
                {
                    var participantsUserIds = GetParticipantsUserIds(room.RoomId);
                    var participantsUserNames = new List<string>();
                    foreach (var userId in participantsUserIds)
                    {
                        var user = await userRepository.GetByUserIdAsync(userId);
                        if (user != null)
                        {
                            participantsUserNames.Add(user.Username);
                        }
                    }
                    roomsWithParticipants.Add(new RoomDto
                    {
                        RoomId = room.RoomId,
                        Name = room.Name,
                        ParticipantCount = participantsUserIds.Count,
                        Participants = participantsUserNames
                    });
                }
                return roomsWithParticipants;
            }
        }

        private List<int> GetParticipantsUserIds(int roomId)
        {
            if (_roomConnections.TryGetValue(roomId, out var connections))
            {
                lock (connections)
                {
                    return connections
                        .Where(socket => _socketUsers.TryGetValue(socket, out var userId))
                        .Select(socket => _socketUsers[socket])
                        .ToList();
                }
            }
            return new List<int>();
        }

        // 사용자를 특정 방에 입장시킵니다.
        public void JoinRoom(int roomId, System.Net.WebSockets.WebSocket socket, int userId)
        {
            if (_roomConnections.TryGetValue(roomId, out var connections))
            {
                lock (connections) // 리스트 수정 시 동기화 필요
                {
                    if (!connections.Contains(socket))
                    {
                        connections.Add(socket);
                    }
                }
                _socketUsers.TryAdd(socket, userId);
                Log.Information($"User {userId} joined room {roomId}");
            }
        }

        // 사용자가 연결을 끊거나 방을 나갈 때 처리합니다.
        public void LeaveRoom(int roomId, System.Net.WebSockets.WebSocket socket)
        {
            if (_roomConnections.TryGetValue(roomId, out var connections))
            {
                lock (connections)
                {
                    connections.Remove(socket);
                }
                // 여기서는 _socketUsers에서 제거하지 않음 (RemoveClient에서 처리)
                Log.Information($"Socket removed from room {roomId}");
            }
        }

        // 특정 방에 있는 모든 사용자에게 메시지를 브로드캐스트합니다.
        public async Task BroadcastToRoomAsync(int roomId, string message)
        {
            if (_roomConnections.TryGetValue(roomId, out var connections))
            {
                List<System.Net.WebSockets.WebSocket> targets;
                lock (connections)
                {
                    targets = connections.ToList(); // 현재 접속자 목록 복사
                }

                var buffer = System.Text.Encoding.UTF8.GetBytes(message);
                var segment = new ArraySegment<byte>(buffer);

                foreach (var socket in targets)
                {
                    if (socket.State == WebSocketState.Open)
                    {
                        await socket.SendAsync(segment, WebSocketMessageType.Text, true, CancellationToken.None);
                    }
                }
            }
        }

        // 사용자가 연결을 끊었을 때 모든 방에서 제거하는 함수
        public void RemoveClient(System.Net.WebSockets.WebSocket socket)
        {
            // 1. 사용자 매핑 정보에서 제거
            var username = GetUsername(socket);
            if (!string.IsNullOrEmpty(username))
            {
                _connectedUsers.TryRemove(username, out _);
                Log.Information($"User {username} disconnected.");
            }

            if (_socketUsers.TryRemove(socket, out var userId))
            {
                Log.Information($"User ID {userId} mapping removed.");
            }

            // 2. 모든 방을 순회하며 해당 소켓이 있으면 제거
            foreach (var roomId in _roomConnections.Keys)
            {
                LeaveRoom(roomId, socket);
            }
        }
    }
}
