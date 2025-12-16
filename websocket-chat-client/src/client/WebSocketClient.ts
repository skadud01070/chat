// 서버와의 WebSocket 통신을 관리하는 클라이언트 클래스입니다.
export class WebSocketClient {
    // 현재 로그인한 사용자 정보
    private userId: number = 0;
    private username: string = "";

    // UI 업데이트를 위한 콜백 함수들 (main.ts에서 할당)
    public onLoginSuccess: ((username: string) => void) | null = null;
    public onRoomCreated: ((room: any) => void) | null = null;
    public onJoinSuccess: ((roomId: number) => void) | null = null;
    public onNewMessage: ((message: any) => void) | null = null;
    public onRecentMessages: ((messages: any[]) => void) | null = null;

    constructor(url: string) {
        this.url = url;
    }

    // 서버에 연결을 시도하는 함수
    public connect(): void {
        this.socket = new WebSocket(this.url);

        // 연결이 성공했을 때 실행되는 함수
        this.socket.onopen = () => {
            console.log('Connected to WebSocket server');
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
                        this.userId = data.payload.userId;
                        this.username = data.payload.username;
                        if (this.onLoginSuccess) this.onLoginSuccess(this.username);
                        break;
                    case 'REGISTER_SUCCESS': // 회원가입 성공 시
                        alert('Registration successful! Please login.');
                        break;
                    case 'ROOM_CREATED': // 방 생성 성공 시
                        if (this.onRoomCreated) this.onRoomCreated(data.payload);
                        break;
                    case 'JOIN_SUCCESS': // 방 입장 성공 시
                        if (this.onJoinSuccess) this.onJoinSuccess(data.payload.roomId);
                        break;
                    case 'NEW_MESSAGE': // 실시간 새 메시지 수신 시
                        if (this.onNewMessage) this.onNewMessage(data.payload);
                        break;
                    case 'RECENT_MESSAGES': // 최근 메시지 목록 수신 시
                        if (this.onRecentMessages) this.onRecentMessages(data.payload);
                        break;
                    case 'ERROR': // 에러 발생 시
                        alert(`Error: ${data.payload}`);
                        break;
                    default: // 그 외 메시지
                        console.log('Unknown message:', data);
                        break;
                }
            } catch (e) {
                console.log('Received raw:', event.data);
            }
        };

        // 연결이 끊어졌을 때 실행되는 함수
        this.socket.onclose = () => {
            console.log('Disconnected from WebSocket server');
        };

        // 에러가 발생했을 때 실행되는 함수
        this.socket.onerror = (error) => {
            console.error('WebSocket error:', error);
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

    // 방 생성 요청
    public createRoom(name: string): void {
        this.sendJson('CREATE_ROOM', { name });
    }

    // 방 입장 요청
    public joinRoom(roomId: number): void {
        this.sendJson('JOIN_ROOM', { roomId, userId: this.userId });
    }

    // 채팅 메시지를 보내는 함수
    public sendMessage(roomId: number, content: string): void {
        this.sendJson('SEND_MESSAGE', {
            roomId,
            userId: this.userId,
            username: this.username,
            content
        });
    }

    // JSON 형태로 메시지를 서버에 보내는 내부 함수
    private sendJson(type: string, payload: any): void {
        if (this.socket && this.socket.readyState === WebSocket.OPEN) {
            const message = JSON.stringify({ type, payload });
            this.socket.send(message);
        } else {
            console.error('WebSocket is not open');
            alert('Connection lost. Please refresh.');
        }
    }
}
