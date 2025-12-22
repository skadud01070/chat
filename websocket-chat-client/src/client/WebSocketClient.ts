// 서버와의 WebSocket 통신을 관리하는 클라이언트 클래스입니다.
export class WebSocketClient {
    // 현재 로그인한 사용자 정보
    private userId: number = 0;
    private username: string = "";
    private url: string;
    private socket!: WebSocket;

    // UI 업데이트를 위한 콜백 함수들 (main.ts에서 할당)
    public onLoginSuccess: ((username: string) => void) | null = null;
    public onRoomCreated: ((room: any) => void) | null = null;
    public onJoinSuccess: ((roomId: number) => void) | null = null;
    public onNewMessage: ((message: any) => void) | null = null;
    public onRecentMessages: ((messages: any[]) => void) | null = null;
    public onRoomsList: ((rooms: any[]) => void) | null = null;
    public onUsersList: ((users: any[]) => void) | null = null;
    public onLoginUsersList: ((users: any[]) => void) | null = null;

    // 재연결 관련 변수
    private reconnectInterval: number = 3000; // 3초
    private isReconnecting: boolean = false;
    private savedPassword: string = ""; // 재접속 시 자동 로그인을 위해 저장

    // 현재 접속 중인 방 ID (재접속 시 복구용)
    private currentRoomId: number | null = null;

    constructor(url: string) {
        this.url = url;
    }

    // 서버에 연결을 시도하는 함수
    public connect(): void {
        this.socket = new WebSocket(this.url);

        // 연결이 성공했을 때 실행되는 함수
        this.socket.onopen = () => {
            console.log('Connected to WebSocket server');
            this.isReconnecting = false;

            // 재연결 성공 시, 저장된 정보가 있다면 자동 로그인 및 방 입장 시도
            if (this.username && this.savedPassword) {
                console.log('Attempting auto-login...');
                this.login(this.username, this.savedPassword);
            }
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

                        // 자동 로그인 후, 이전에 있던 방이 있다면 재입장 시도
                        if (this.currentRoomId !== null) {
                            console.log(`Attempting to re-join room ${this.currentRoomId}...`);
                            this.joinRoom(this.currentRoomId);
                        }
                        break;
                    case 'REGISTER_SUCCESS': // 회원가입 성공 시
                        alert('Registration successful! Please login.');
                        break;
                    case 'ROOM_CREATED': // 방 생성 성공 시
                        if (this.onRoomCreated) this.onRoomCreated(data.payload);
                        break;
                    case 'ROOMS_LIST': // 방 목록 수신 시
                        if (this.onRoomsList) this.onRoomsList(data.payload);
                        break;
                    case 'USERS_LIST': // 사용자 목록 수신 시
                        if (this.onUsersList) this.onUsersList(data.payload);
                        break;
                    case 'LOGIN_USERS_LIST':
                        if (this.onLoginUsersList) this.onLoginUsersList(data.payload);
                        break;
                    case 'JOIN_SUCCESS': // 방 입장 성공 시
                        this.currentRoomId = data.payload.roomId; // 현재 방 ID 저장
                        if (this.onJoinSuccess) this.onJoinSuccess(data.payload.roomId);
                        break;
                    case 'NEW_MESSAGE': // 실시간 새 메시지 수신 시
                        if (this.onNewMessage) this.onNewMessage(data.payload);
                        break;
                    case 'RECENT_MESSAGES': // 최근 메시지 목록 수신 시
                        if (this.onRecentMessages) this.onRecentMessages(data.payload);
                        break;
                    case 'ERROR': // 에러 발생 시
                        // 로그인 실패 시 (비밀번호 변경 등) 재시도 중단
                        if (data.payload === "Invalid username or password" && this.isReconnecting) {
                            console.log("Auto-login failed. Clearing credentials.");
                            this.savedPassword = "";
                            this.currentRoomId = null;
                        }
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

            // 의도적인 종료가 아니라면 재연결 시도
            if (!this.isReconnecting) {
                this.isReconnecting = true;
                console.log(`Reconnecting in ${this.reconnectInterval / 1000} seconds...`);
                setTimeout(() => {
                    this.connect();
                }, this.reconnectInterval);
            }
        };

        // 에러가 발생했을 때 실행되는 함수
        this.socket.onerror = (error) => {
            console.error('WebSocket error:', error);
            // 에러 발생 시에도 onclose가 호출되므로 거기서 재연결 처리
        };
    }

    // 로그인 요청을 보내는 함수
    public login(username: string, password: string): void {
        this.username = username;
        this.savedPassword = password;
        this.sendJson('LOGIN', { username, password });
    }

    public setAutoLogin(username: string, password: string): void {
        this.username = username;
        this.savedPassword = password;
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

    //방 목록 요청
    public getRooms(): void {
        this.sendJson('GET_ROOMS', {});
    }

    // 사용자 목록 요청
    public getUsers(): void {
        this.sendJson('GET_USERS', {});
    }

    public getLoginUsers(): void {
        this.sendJson('GET_LOGIN_USERS', {});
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
