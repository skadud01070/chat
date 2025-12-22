import './style.css'
import { WebSocketClient } from './client/WebSocketClient';
import { ChatUI } from './ui/ChatUI';


// WebSocket 클라이언트 생성 및 서버 연결 시도
const client = new WebSocketClient('ws://localhost:5000/ws');
const ui = new ChatUI(client);
client.connect();