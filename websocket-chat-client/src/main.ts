import './style.css'
import { WebSocketClient } from './client/WebSocketClient';

document.querySelector<HTMLDivElement>('#app')!.innerHTML = `
  <div>
    <h1>WebSocket Chat</h1>
    
    <div id="auth-section" class="card">
      <h2>Login / Register</h2>
      <input type="text" id="usernameInput" placeholder="Username" style="display:block; margin: 5px auto; padding: 5px;">
      <input type="password" id="passwordInput" placeholder="Password" style="display:block; margin: 5px auto; padding: 5px;">
      <button id="loginButton" type="button">Login</button>
      <button id="registerButton" type="button">Register</button>
    </div>

    <div id="chat-section" class="card" style="display:none;">
      <div id="messages" style="height: 300px; overflow-y: scroll; border: 1px solid #ccc; padding: 10px; margin-bottom: 10px; text-align: left;"></div>
      <input type="text" id="messageInput" placeholder="Type a message..." style="width: 70%; padding: 5px;">
      <button id="sendButton" type="button">Send</button>
    </div>
  </div>
`

const client = new WebSocketClient('ws://localhost:5000/ws');
client.connect();

const loginButton = document.getElementById('loginButton');
const registerButton = document.getElementById('registerButton');
const usernameInput = document.getElementById('usernameInput') as HTMLInputElement;
const passwordInput = document.getElementById('passwordInput') as HTMLInputElement;

if (loginButton && registerButton && usernameInput && passwordInput) {
    loginButton.addEventListener('click', () => {
        const username = usernameInput.value;
        const password = passwordInput.value;
        if (username && password) {
            client.login(username, password);
        } else {
            alert('Username and password required');
        }
    });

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

const sendButton = document.getElementById('sendButton');
const messageInput = document.getElementById('messageInput') as HTMLInputElement;

if (sendButton && messageInput) {
    sendButton.addEventListener('click', () => {
        const message = messageInput.value;
        if (message) {
            client.sendMessage(message);
            messageInput.value = '';
        }
    });

    messageInput.addEventListener('keypress', (e) => {
        if (e.key === 'Enter') {
            const message = messageInput.value;
            if (message) {
                client.sendMessage(message);
                messageInput.value = '';
            }
        }
    });
}
