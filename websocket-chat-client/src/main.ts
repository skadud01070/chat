import './style.css'
import { WebSocketClient } from './client/WebSocketClient';
import { ChatUI } from './ui/ChatUI';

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
        <h3>Your Created Rooms</h3>
        <ul id="createdRoomsList" style="list-style: none; padding: 0;"></ul>
      </div>
      <div id="userList" style="margin-top: 20px;">
        <h3>User List</h3>
        <ul id="usersList" style="list-style: none; padding: 0;"></ul>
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
`;

// WebSocket 클라이언트 생성 및 서버 연결 시도
const client = new WebSocketClient('ws://localhost:5000/ws');
const ui = new ChatUI(client);
client.connect();