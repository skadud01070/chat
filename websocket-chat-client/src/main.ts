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

    <!-- 채팅 섹션 (처음에는 숨김) -->
    <div id="chat-section" class="card" style="display:none;">
      <div id="messages" style="height: 300px; overflow-y: scroll; border: 1px solid #ccc; padding: 10px; margin-bottom: 10px; text-align: left;"></div>
      <input type="text" id="messageInput" placeholder="Type a message..." style="width: 70%; padding: 5px;">
      <button id="sendButton" type="button">Send</button>
    </div>
  </div>
`

// WebSocket 클라이언트 생성 및 서버 연결 시도
const client = new WebSocketClient('ws://localhost:5000/ws');
client.connect();

// HTML 요소들을 가져옵니다.
const loginButton = document.getElementById('loginButton');
const registerButton = document.getElementById('registerButton');
const usernameInput = document.getElementById('usernameInput') as HTMLInputElement;
const passwordInput = document.getElementById('passwordInput') as HTMLInputElement;

// 로그인/회원가입 버튼 이벤트 리스너 등록
if (loginButton && registerButton && usernameInput && passwordInput) {
    // 로그인 버튼 클릭 시
    loginButton.addEventListener('click', () => {
        const username = usernameInput.value;
        const password = passwordInput.value;
        if (username && password) {
            client.login(username, password);
        } else {
            alert('Username and password required');
        }
    });

    // 회원가입 버튼 클릭 시
    registerButton.addEventListener('click', () => {
        const username = usernameInput.value;
        const password = passwordInput.value;
        if (username && password) {
            client.register(username, password);
        } else {
            alert('Username and password required');
        }
    });
}

// 채팅 관련 요소 가져오기
const sendButton = document.getElementById('sendButton');
const messageInput = document.getElementById('messageInput') as HTMLInputElement;

// 메시지 전송 이벤트 리스너 등록
if (sendButton && messageInput) {
    // 전송 버튼 클릭 시
    sendButton.addEventListener('click', () => {
        const message = messageInput.value;
        if (message) {
            client.sendMessage(message);
            messageInput.value = ''; // 입력창 비우기
        }
    });

    // 입력창에서 엔터 키 눌렀을 때
    messageInput.addEventListener('keypress', (e) => {
        if (e.key === 'Enter') {
            const message = messageInput.value;
            if (message) {
                client.sendMessage(message);
                messageInput.value = ''; // 입력창 비우기
            }
        }
    });
}
