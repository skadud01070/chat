import './style.css'
import { WebSocketClient } from './client/WebSocketClient';

// HTML 구조를 동적으로 생성하여 화면에 표시합니다.
document.querySelector<HTMLDivElement>('#app')!.innerHTML = `
  <div>
    <h1>WebSocket Chat</h1>
    
    <!-- 로그인/회원가입 섹션 -->
    <div id="auth-section" class="card">
      <h2>Login / Register</h2>
      <input type="text" id="usernameInput" placeholder="Username" style="display:block; margin: 5px auto; padding: 5px;">
      <input type="password" id="passwordInput" placeholder="Password" style="display:block; margin: 5px auto; padding: 5px;">
      <button id="loginButton" type="button">Login</button>
      <button id="registerButton" type="button">Register</button>
    </div>

    <!-- 로비 섹션 (방 생성/입장) -->
    <div id="lobby-section" class="card" style="display:none;">
      <h2>Lobby</h2>
      <p>Welcome, <span id="currentUser"></span>!</p>
      
      <div style="border: 1px solid #ccc; padding: 10px; margin-bottom: 10px;">
        <h3>Create Room</h3>
        <input type="text" id="roomNameInput" placeholder="Room Name" style="padding: 5px;">
        <button id="createRoomButton" type="button">Create</button>
      </div>

      <div style="border: 1px solid #ccc; padding: 10px;">
        <h3>Join Room</h3>
        <input type="number" id="roomIdInput" placeholder="Room ID" style="padding: 5px;">
        <button id="joinRoomButton" type="button">Join</button>
      </div>
      
      <div id="roomList" style="margin-top: 20px;">
        <!-- 방 목록이 여기에 표시될 수 있음 (현재는 생성된 방만 표시) -->
        <h3>Your Created Rooms</h3>
        <ul id="createdRoomsList" style="list-style: none; padding: 0;"></ul>
      </div>
    </div>

    <!-- 채팅 섹션 -->
    <div id="chat-section" class="card" style="display:none;">
      <h2>Chat Room <span id="currentRoomId"></span></h2>
      <div id="messages" style="height: 300px; overflow-y: scroll; border: 1px solid #ccc; padding: 10px; margin-bottom: 10px; text-align: left; background: #f9f9f9;"></div>
      <input type="text" id="messageInput" placeholder="Type a message..." style="width: 70%; padding: 5px;">
      <button id="sendButton" type="button">Send</button>
      <button id="leaveButton" type="button" style="background-color: #ff4444; color: white; margin-left: 10px;">Leave</button>
    </div>
  </div>
`

// WebSocket 클라이언트 생성 및 서버 연결 시도
const client = new WebSocketClient('ws://localhost:5000/ws');
client.connect();

// 상태 변수
let currentRoomId: number | null = null;

// --- UI 요소 가져오기 ---
const authSection = document.getElementById('auth-section')!;
const lobbySection = document.getElementById('lobby-section')!;
const chatSection = document.getElementById('chat-section')!;

const loginButton = document.getElementById('loginButton')!;
const registerButton = document.getElementById('registerButton')!;
const usernameInput = document.getElementById('usernameInput') as HTMLInputElement;
const passwordInput = document.getElementById('passwordInput') as HTMLInputElement;

const createRoomButton = document.getElementById('createRoomButton')!;
const roomNameInput = document.getElementById('roomNameInput') as HTMLInputElement;
const joinRoomButton = document.getElementById('joinRoomButton')!;
const roomIdInput = document.getElementById('roomIdInput') as HTMLInputElement;
const createdRoomsList = document.getElementById('createdRoomsList')!;

const sendButton = document.getElementById('sendButton')!;
const messageInput = document.getElementById('messageInput') as HTMLInputElement;
const leaveButton = document.getElementById('leaveButton')!;
const messagesDiv = document.getElementById('messages')!;

// --- WebSocket 이벤트 핸들러 연결 ---

client.onLoginSuccess = (username) => {
    document.getElementById('currentUser')!.textContent = username;
    authSection.style.display = 'none';
    lobbySection.style.display = 'block';
};

client.onRoomCreated = (room) => {
    const li = document.createElement('li');
    li.textContent = `ID: ${room.RoomId} | Name: ${room.Name}`;
    li.style.cursor = 'pointer';
    li.style.color = 'blue';
    li.style.textDecoration = 'underline';
    li.onclick = () => {
        client.joinRoom(room.RoomId);
    };
    createdRoomsList.appendChild(li);
    alert(`Room created: ${room.Name} (ID: ${room.RoomId})`);
};

client.onJoinSuccess = (roomId) => {
    currentRoomId = roomId;
    document.getElementById('currentRoomId')!.textContent = roomId.toString();
    lobbySection.style.display = 'none';
    chatSection.style.display = 'block';
    messagesDiv.innerHTML = ''; // 이전 메시지 초기화
};

client.onNewMessage = (msg) => {
    addMessageToUI(msg.username, msg.content);
};

client.onRecentMessages = (messages) => {
    // 최근 메시지는 역순(최신순)으로 올 수 있으므로 뒤집어서 보여주거나, 서버 정렬 확인 필요
    // 서버는 ORDER BY SentAt DESC로 줌 -> 최신이 먼저 옴.
    // UI에는 과거 -> 최신 순으로 쌓아야 하므로 reverse() 필요
    [...messages].reverse().forEach(msg => {
        addMessageToUI(msg.Username, msg.Content); // 대소문자 주의 (Dapper dynamic은 DB 컬럼명 따름)
    });
};

function addMessageToUI(sender: string, text: string) {
    const messageElement = document.createElement('div');
    messageElement.textContent = `${sender}: ${text}`;
    messageElement.style.color = 'black'; // 글자색을 검정색으로 지정
    messageElement.style.padding = '5px';
    messageElement.style.borderBottom = '1px solid #eee';
    messagesDiv.appendChild(messageElement);
    messagesDiv.scrollTop = messagesDiv.scrollHeight;
}

// --- DOM 이벤트 리스너 ---

loginButton.addEventListener('click', () => {
    const username = usernameInput.value;
    const password = passwordInput.value;
    if (username && password) client.login(username, password);
});

registerButton.addEventListener('click', () => {
    const username = usernameInput.value;
    const password = passwordInput.value;
    if (username && password) client.register(username, password);
});

createRoomButton.addEventListener('click', () => {
    const name = roomNameInput.value;
    if (name) client.createRoom(name);
});

joinRoomButton.addEventListener('click', () => {
    const roomId = parseInt(roomIdInput.value);
    if (roomId) client.joinRoom(roomId);
});

sendButton.addEventListener('click', () => {
    const message = messageInput.value;
    if (message && currentRoomId) {
        client.sendMessage(currentRoomId, message);
        messageInput.value = '';
    }
});

messageInput.addEventListener('keypress', (e) => {
    if (e.key === 'Enter') {
        const message = messageInput.value;
        if (message && currentRoomId) {
            client.sendMessage(currentRoomId, message);
            messageInput.value = '';
        }
    }
});

leaveButton.addEventListener('click', () => {
    // 현재는 서버에 Leave 메시지를 보내는 기능이 없으므로 UI만 전환
    // (실제로는 서버에도 알려야 완벽하지만, 연결 끊김 처리는 되어 있음)
    // 간단히 새로고침하거나 로비로 이동
    chatSection.style.display = 'none';
    lobbySection.style.display = 'block';
    currentRoomId = null;
    messagesDiv.innerHTML = '';
});
