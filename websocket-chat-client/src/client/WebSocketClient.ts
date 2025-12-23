import { EventEmitter } from '../utils/EventEmitter';
import type { User, Message, WebSocketMessage } from '../types/models';
import { MessageType } from '../types/models';
import { AppState } from '../state/AppState';
import { ErrorHandler, AppError, ErrorType } from '../utils/ErrorHandler';
import { toast, ToastType } from '../ui/components/Toast';

interface WebSocketEvents {
    connectionLost: void;
}

// 서버와의 WebSocket 통신을 관리하는 클라이언트 클래스입니다.
export class WebSocketClient extends EventEmitter<WebSocketEvents> {
    private url: string;
    private socket!: WebSocket;
    private appState: AppState;

    // 재연결 관련 변수
    private reconnectInterval: number = 3000; // 3초
    private isReconnecting: boolean = false;
    private savedPassword: string = ""; // 재접속 시 자동 로그인을 위해 저장

    constructor(url: string) {
        super();
        this.url = url;
        this.appState = AppState.getInstance();
    }

    // 서버에 연결을 시도하는 함수
    public connect(): void {
        this.socket = new WebSocket(this.url);

        // 연결이 성공했을 때 실행되는 함수
        this.socket.onopen = () => {
            console.log('Connected to WebSocket server');
            this.isReconnecting = false;
            this.appState.setState({ isConnected: true });
            toast.show('Connected to server', ToastType.SUCCESS);

            // 재연결 성공 시, 저장된 정보가 있다면 자동 로그인 및 방 입장 시도
            const currentUser = this.appState.getCurrentUser();
            if (currentUser && this.savedPassword) {
                console.log('Attempting auto-login...');
                this.login(currentUser.Username, this.savedPassword);
            }
        };

        // 서버로부터 메시지를 받았을 때 실행되는 함수
        this.socket.onmessage = (event) => {
            try {
                // 받은 메시지(JSON 문자열)를 객체로 변환
                const data: WebSocketMessage = JSON.parse(event.data);
                console.log('Received:', data);

                // 메시지 타입에 따라 다른 동작 수행
                switch (data.type) {
                    case MessageType.LOGIN_SUCCESS: // 로그인 성공 시
                        const user: User = {
                            UserId: data.payload.userId,
                            Username: data.payload.username
                        };
                        this.appState.setState({ user });
                        toast.show(`Welcome, ${user.Username}!`, ToastType.SUCCESS);

                        // 자동 로그인 후, 이전에 있던 방이 있다면 재입장 시도
                        const currentRoom = this.appState.getCurrentRoom();
                        if (currentRoom) {
                            console.log(`Attempting to re-join room ${currentRoom.RoomId}...`);
                            this.joinRoom(currentRoom.RoomId);
                        }
                        break;
                    case MessageType.REGISTER_SUCCESS: // 회원가입 성공 시
                        toast.show('Registration successful! Please login.', ToastType.SUCCESS);
                        break;
                    case MessageType.ROOM_CREATED: // 방 생성 성공 시
                        // 방 목록은 ROOMS_LIST로 갱신되거나 여기서 추가할 수 있음.
                        // 여기서는 단순히 알림만 띄우고 목록 갱신 요청을 보낼 수도 있음.
                        toast.show(`Room Created: ${data.payload.Name}`, ToastType.SUCCESS);
                        this.getRooms(); // Refresh list
                        break;
                    case MessageType.ROOMS_LIST: // 방 목록 수신 시
                        this.appState.setState({ rooms: data.payload });
                        break;
                    case MessageType.USERS_LIST: // 사용자 목록 수신 시
                        // 전체 사용자 목록은 현재 State에 없지만 필요하다면 추가 가능
                        // 우선은 UI에서 직접 처리하던 것을 State로 옮길지 고민.
                        // AppState에 users 추가했으므로 업데이트
                        this.appState.setState({ users: data.payload });
                        break;
                    case MessageType.LOGIN_USERS_LIST:
                        // 현재 접속자 목록 (별도 처리 필요하면 State 확장)
                        break;
                    case MessageType.JOIN_SUCCESS: // 방 입장 성공 시
                        const roomId = data.payload.roomId;
                        // 방 정보를 찾아서 currentRoom 설정
                        const room = this.appState.getRooms().find(r => r.RoomId === roomId);
                        if (room) {
                            this.appState.setState({ currentRoom: room, messages: [] });
                            toast.show(`Joined room: ${room.Name}`, ToastType.SUCCESS);
                        } else {
                            // 방 목록에 없을 경우 (새로고침 등) 방 목록 다시 요청 후 설정 필요할 수 있음
                            this.getRooms();
                            // 임시로 ID만 가진 객체 설정
                            this.appState.setState({ currentRoom: { RoomId: roomId, Name: 'Unknown', ParticipantCount: 0 }, messages: [] });
                        }
                        break;
                    case MessageType.NEW_MESSAGE: // 실시간 새 메시지 수신 시
                        const newMessage: Message = {
                            Username: data.payload.username,
                            Content: data.payload.content,
                            SentAt: data.payload.sentAt
                        };
                        this.appState.setState({
                            messages: [...this.appState.getMessages(), newMessage]
                        });
                        break;
                    case MessageType.RECENT_MESSAGES: // 최근 메시지 목록 수신 시
                        this.appState.setState({ messages: data.payload.reverse() }); // 서버에서 최신순으로 오면 역순 정렬 필요할수도
                        break;
                    case MessageType.ERROR: // 에러 발생 시
                        // 로그인 실패 시 (비밀번호 변경 등) 재시도 중단
                        if (data.payload === "Invalid username or password" && this.isReconnecting) {
                            console.log("Auto-login failed. Clearing credentials.");
                            this.savedPassword = "";
                            this.appState.setState({ currentRoom: null });
                        }
                        ErrorHandler.handle(new AppError(ErrorType.SERVER, data.payload));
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
            this.appState.setState({ isConnected: false });
            this.emit('connectionLost', undefined);
            toast.show('Disconnected from server', ToastType.WARNING);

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
        this.savedPassword = password;
        this.sendJson(MessageType.LOGIN, { username, password });
    }

    public setAutoLogin(_username: string, password: string): void {
        this.savedPassword = password;
    }

    // 회원가입 요청을 보내는 함수
    public register(username: string, password: string): void {
        this.sendJson(MessageType.REGISTER, { username, password });
    }

    // 방 생성 요청
    public createRoom(name: string): void {
        this.sendJson(MessageType.CREATE_ROOM, { name });
    }

    // 방 입장 요청
    public joinRoom(roomId: number): void {
        const currentUser = this.appState.getCurrentUser();
        if (!currentUser) {
            toast.show('You must be logged in to join a room', ToastType.ERROR);
            return;
        }
        this.sendJson(MessageType.JOIN_ROOM, { roomId, userId: currentUser.UserId });
    }

    //방 목록 요청
    public getRooms(): void {
        this.sendJson(MessageType.GET_ROOMS, {});
    }

    // 사용자 목록 요청
    public getUsers(): void {
        this.sendJson(MessageType.GET_USERS, {});
    }

    public getLoginUsers(): void {
        this.sendJson(MessageType.GET_LOGIN_USERS, {});
    }

    // 채팅 메시지를 보내는 함수
    public sendMessage(roomId: number, content: string): void {
        const currentUser = this.appState.getCurrentUser();
        if (!currentUser) return;

        this.sendJson(MessageType.SEND_MESSAGE, {
            roomId,
            userId: currentUser.UserId,
            username: currentUser.Username,
            content
        });
    }


    // JSON 형태로 메시지를 서버에 보내는 내부 함수
    private sendJson(type: MessageType, payload: any): void {
        if (this.socket && this.socket.readyState === WebSocket.OPEN) {
            const message = JSON.stringify({ type, payload });
            this.socket.send(message);
        } else {
            console.error('WebSocket is not open');
            toast.show('Connection lost. Please refresh.', ToastType.ERROR);
        }
    }
}
