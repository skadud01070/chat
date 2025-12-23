using System.Collections.Concurrent;
using System.Net.WebSockets;
using ChatServer.Models;
using ChatServer.Models.DTOs;
using ChatServer.Repositories.Interfaces;
using Serilog;
using Microsoft.Extensions.DependencyInjection;

namespace ChatServer.Services
{
    /// <summary>
    /// 메모리 상에서 활성 채팅방과 접속자들의 WebSocket 연결을 관리하는 서비스 클래스입니다.
    /// </summary>
    public class ChatRoomManager
    {
        private readonly IServiceScopeFactory _scopeFactory;

        // 메모리 상에 로드된 채팅방 목록 (Key: RoomId, Value: ChatRoom)
        private readonly ConcurrentDictionary<int, ChatRoom> _activeRooms = new();

        // 각 채팅방에 접속해 있는 WebSocket 연결 목록 (Key: RoomId, Value: List of WebSockets)
        private readonly ConcurrentDictionary<int, List<System.Net.WebSockets.WebSocket>> _roomConnections = new();

        // WebSocket 연결이 어떤 사용자인지 매핑 (Key: WebSocket, Value: UserId)
        private readonly ConcurrentDictionary<System.Net.WebSockets.WebSocket, int> _socketUsers = new();

        // 접속 중인 사용자 관리 (Key: Username, Value: WebSocket)
        private readonly ConcurrentDictionary<string, System.Net.WebSockets.WebSocket> _connectedUsers = new();

        public ChatRoomManager(IServiceScopeFactory scopeFactory)
        {
            _scopeFactory = scopeFactory;
        }

        /// <summary>
        /// 새로운 접속자를 관리 목록에 추가합니다.
        /// </summary>
        /// <param name="username">사용자 이름</param>
        /// <param name="socket">WebSocket 연결</param>
        /// <param name="userId">사용자 ID</param>
        /// <returns>추가 성공 여부 (이미 접속 중인 경우 false)</returns>
        public bool TryAddUser(string username, System.Net.WebSockets.WebSocket socket, int userId)
        {
            if (_connectedUsers.TryAdd(username, socket))
            {
                _socketUsers.TryAdd(socket, userId);
                return true;
            }
            return false;
        }

        /// <summary>
        /// 특정 사용자가 현재 접속 중인지 확인합니다.
        /// </summary>
        public bool IsUserConnected(string username)
        {
            return _connectedUsers.ContainsKey(username);
        }

        /// <summary>
        /// WebSocket 연결에 대응하는 사용자 이름을 가져옵니다.
        /// </summary>
        public string? GetUsername(System.Net.WebSockets.WebSocket socket)
        {
            return _connectedUsers.FirstOrDefault(x => x.Value == socket).Key;
        }

        /// <summary>
        /// 서버 시작 시 DB에 있는 모든 채팅방 정보를 메모리로 로드합니다.
        /// </summary>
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

        /// <summary>
        /// 새로운 채팅방을 생성하고 메모리에 등록합니다.
        /// </summary>
        /// <param name="name">방 이름</param>
        /// <returns>생성된 방 정보 DTO, 실패 시 null</returns>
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

        /// <summary>
        /// 모든 채팅방 목록과 현재 접속자 정보를 가져옵니다. (N+1 문제 해결 버전)
        /// </summary>
        public async Task<IEnumerable<RoomDto>> GetAllRoomsAsync()
        {
            using (var scope = _scopeFactory.CreateScope())
            {
                var userRepository = scope.ServiceProvider.GetRequiredService<IUserRepository>();
                
                // 1. 모든 참가자 ID 수집 (N+1 방지)
                var allParticipantIds = _roomConnections.Values
                    .SelectMany(connections => {
                        lock(connections) {
                            return connections
                                .Where(s => _socketUsers.TryGetValue(s, out _))
                                .Select(s => _socketUsers[s])
                                .ToList();
                        }
                    })
                    .Distinct()
                    .ToList();

                // 2. 단일 쿼리로 모든 사용자 정보 조회
                var users = await userRepository.GetUsersByIdsAsync(allParticipantIds);
                var userDict = users.ToDictionary(u => u.UserId, u => u.Username);

                var roomsWithParticipants = new List<RoomDto>();

                foreach (var room in _activeRooms.Values)
                {
                    var participantsUserIds = GetParticipantsUserIds(room.RoomId);
                    var participantsUserNames = participantsUserIds
                        .Where(id => userDict.ContainsKey(id))
                        .Select(id => userDict[id])
                        .ToList();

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

        /// <summary>
        /// 특정 방에 접속 중인 사용자 ID 목록을 가져옵니다.
        /// </summary>
        private List<int> GetParticipantsUserIds(int roomId)
        {
            if (_roomConnections.TryGetValue(roomId, out var connections))
            {
                lock (connections)
                {
                    var result = new List<int>();
                    foreach (var socket in connections)
                    {
                        if (_socketUsers.TryGetValue(socket, out var userId))
                        {
                            result.Add(userId);
                        }
                    }
                    return result;
                }
            }
            return new List<int>();
        }

        /// <summary>
        /// 사용자를 특정 채팅방의 접속 목록에 추가합니다.
        /// </summary>
        public void JoinRoom(int roomId, System.Net.WebSockets.WebSocket socket, int userId)
        {
            if (_roomConnections.TryGetValue(roomId, out var connections))
            {
                lock (connections)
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

        /// <summary>
        /// 사용자를 특정 채팅방의 접속 목록에서 제거합니다.
        /// </summary>
        public void LeaveRoom(int roomId, System.Net.WebSockets.WebSocket socket)
        {
            if (_roomConnections.TryGetValue(roomId, out var connections))
            {
                lock (connections)
                {
                    connections.Remove(socket);
                }
                Log.Information($"Socket removed from room {roomId}");
            }
        }

        /// <summary>
        /// 특정 채팅방에 있는 모든 접속자에게 메시지를 전송합니다.
        /// </summary>
        /// <param name="roomId">방 ID</param>
        /// <param name="buffer">전송할 메시지 바이트 배열</param>
        public async Task BroadcastToRoomAsync(int roomId, byte[] buffer)
        {
            if (_roomConnections.TryGetValue(roomId, out var connections))
            {
                List<System.Net.WebSockets.WebSocket> targets;
                lock (connections)
                {
                    targets = connections.ToList();
                }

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

        /// <summary>
        /// 클라이언트 연결이 종료되었을 때 모든 관리 목록에서 제거합니다.
        /// </summary>
        public void RemoveClient(System.Net.WebSockets.WebSocket socket)
        {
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

            foreach (var roomId in _roomConnections.Keys)
            {
                LeaveRoom(roomId, socket);
            }
        }
    }
}
