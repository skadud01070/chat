// 서버와의 WebSocket 통신을 관리하는 클라이언트 클래스입니다.
export class WebSocketClient {
    private socket: WebSocket | null = null; // 실제 WebSocket 객체
    private url: string; // 접속할 서버 주소

    constructor(url: string) {
        this.url = url;
    }

    // 서버에 연결을 시도하는 함수
    public connect(): void {
        this.socket = new WebSocket(this.url);

        // 연결이 성공했을 때 실행되는 함수
        this.socket.onopen = () => {
            console.log('Connected to WebSocket server');
            this.addMessage('System', 'Connected to server');
        };

        // 서버로부터 메시지를 받았을 때 실행되는 함수
        this.socket.onmessage = (event) => {
            try {
                // 받은 메시지(JSON 문자열)를 객체로 변환
                const data = JSON.parse(event.data);
                console.log('Received:', data);

                // 메시지 타입에 따라 다른 동작 수행
                switch (data.type) {
                    case 'LOGIN_SUCCESS': // 로그인 성공 시
                        this.addMessage('System', data.payload);
                        // 로그인 창 숨기고 채팅 창 보여주기
                        document.getElementById('auth-section')!.style.display = 'none';
                        document.getElementById('chat-section')!.style.display = 'block';
                        break;
                    case 'REGISTER_SUCCESS': // 회원가입 성공 시
                        this.addMessage('System', data.payload);
                        break;
                    case 'ERROR': // 에러 발생 시
                        this.addMessage('Error', data.payload);
                        break;
                    default: // 그 외 메시지
                        this.addMessage('Server', JSON.stringify(data));
                        break;
                }
            } catch (e) {
                // JSON 형식이 아닐 경우 있는 그대로 출력
                console.log('Received raw:', event.data);
                this.addMessage('Server', event.data);
            }
        };

        // 연결이 끊어졌을 때 실행되는 함수
        this.socket.onclose = () => {
            console.log('Disconnected from WebSocket server');
            this.addMessage('System', 'Disconnected from server');
        };

        // 에러가 발생했을 때 실행되는 함수
        this.socket.onerror = (error) => {
            console.error('WebSocket error:', error);
            this.addMessage('System', 'Error occurred');
        };
    }

    // 로그인 요청을 보내는 함수
    public login(username: string, password: string): void {
        this.sendJson('LOGIN', { username, password });
    }

    // 회원가입 요청을 보내는 함수
    public register(username: string, password: string): void {
        this.sendJson('REGISTER', { username, password });
    }

    // 채팅 메시지를 보내는 함수
    public sendMessage(message: string): void {
        // 채팅 메시지 전송 (현재는 CHAT 타입으로 전송)
        this.sendJson('CHAT', { message });
        this.addMessage('You', message);
    }

    // JSON 형태로 메시지를 서버에 보내는 내부 함수
    private sendJson(type: string, payload: any): void {
        if (this.socket && this.socket.readyState === WebSocket.OPEN) {
            const message = JSON.stringify({ type, payload });
            this.socket.send(message);
        } else {
            console.error('WebSocket is not open');
            this.addMessage('System', 'Error: Connection not open');
        }
    }

    // 화면에 메시지를 추가하는 내부 함수
    private addMessage(sender: string, text: string): void {
        const messagesDiv = document.getElementById('messages');
        if (messagesDiv) {
            const messageElement = document.createElement('div');
            messageElement.textContent = `${sender}: ${text}`;
            messagesDiv.appendChild(messageElement);
            // 스크롤을 항상 맨 아래로 유지
            messagesDiv.scrollTop = messagesDiv.scrollHeight;
        }
    }
}
