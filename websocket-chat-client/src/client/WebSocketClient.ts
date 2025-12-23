import { EventEmitter } from '../utils/EventEmitter';
import type { User, Message, WebSocketMessage } from '../types/models';
import { MessageType } from '../types/models';
import { AppState } from '../state/AppState';
import { ErrorHandler, AppError, ErrorType } from '../utils/ErrorHandler';
import { toast, ToastType } from '../ui/components/Toast';

interface WebSocketEvents {
    connectionLost: void;
}

/**
 * WebSocket 연결을 관리하고 서버와 통신하는 클라이언트 클래스입니다.
 * 
 * @example
 * ```typescript
 * const client = new WebSocketClient('ws://localhost:5000/ws');
 * client.connect();
 * ```
 */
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

    /**
     * 서버에 연결을 시도합니다.
     * 연결 성공 시 자동 로그인 및 이전에 있던 방 재입장을 시도합니다.
     */
    public connect(): void {
        this.socket = new WebSocket(this.url);

        this.socket.onopen = () => {
            console.log('Connected to WebSocket server');
            this.isReconnecting = false;
            this.appState.setState({ isConnected: true });
            toast.show('서버에 연결되었습니다.', ToastType.SUCCESS);

            const currentUser = this.appState.getCurrentUser();
            if (currentUser && this.savedPassword) {
                console.log('Attempting auto-login...');
                this.login(currentUser.Username, this.savedPassword);
            }
        };

        this.socket.onmessage = (event) => {
            try {
                const data: WebSocketMessage = JSON.parse(event.data);
                console.log('Received:', data);

                switch (data.type) {
                    case MessageType.LOGIN_SUCCESS:
                        const user: User = {
                            UserId: data.payload.userId,
                            Username: data.payload.username
                        };
                        this.appState.setState({ user });
                        toast.show(`${user.Username}님, 환영합니다!`, ToastType.SUCCESS);

                        const currentRoom = this.appState.getCurrentRoom();
                        if (currentRoom) {
                            console.log(`Attempting to re-join room ${currentRoom.RoomId}...`);
                            this.joinRoom(currentRoom.RoomId);
                        }
                        break;
                    case MessageType.REGISTER_SUCCESS:
                        toast.show('회원가입 성공! 로그인해주세요.', ToastType.SUCCESS);
                        break;
                    case MessageType.ROOM_CREATED:
                        toast.show(`방이 생성되었습니다: ${data.payload.Name}`, ToastType.SUCCESS);
                        this.getRooms();
                        break;
                    case MessageType.ROOMS_LIST:
                        this.appState.setState({ rooms: data.payload });
                        break;
                    case MessageType.USERS_LIST:
                        this.appState.setState({ users: data.payload });
                        break;
                    case MessageType.JOIN_SUCCESS:
                        const roomId = data.payload.roomId;
                        const room = this.appState.getRooms().find(r => r.RoomId === roomId);
                        if (room) {
                            this.appState.setState({ currentRoom: room, messages: [] });
                            toast.show(`방에 입장했습니다: ${room.Name}`, ToastType.SUCCESS);
                        } else {
                            this.getRooms();
                            this.appState.setState({ currentRoom: { RoomId: roomId, Name: 'Unknown', ParticipantCount: 0 }, messages: [] });
                        }
                        break;
                    case MessageType.NEW_MESSAGE:
                        const newMessage: Message = {
                            Username: data.payload.username,
                            Content: data.payload.content,
                            SentAt: data.payload.sentAt
                        };
                        this.appState.setState({
                            messages: [...this.appState.getMessages(), newMessage]
                        });
                        break;
                    case MessageType.RECENT_MESSAGES:
                        this.appState.setState({ messages: data.payload.reverse() });
                        break;
                    case MessageType.ERROR:
                        if (data.payload === "Invalid username or password" && this.isReconnecting) {
                            this.savedPassword = "";
                            this.appState.setState({ currentRoom: null });
                        }
                        ErrorHandler.handle(new AppError(ErrorType.SERVER, data.payload));
                        break;
                    default:
                        console.log('Unknown message:', data);
                        break;
                }
            } catch (e) {
                console.log('Received raw:', event.data);
            }
        };

        this.socket.onclose = () => {
            console.log('Disconnected from WebSocket server');
            this.appState.setState({ isConnected: false });
            this.emit('connectionLost', undefined);
            toast.show('서버와의 연결이 끊어졌습니다.', ToastType.WARNING);

            if (!this.isReconnecting) {
                this.isReconnecting = true;
                console.log(`Reconnecting in ${this.reconnectInterval / 1000} seconds...`);
                setTimeout(() => {
                    this.connect();
                }, this.reconnectInterval);
            }
        };

        this.socket.onerror = (error) => {
            console.error('WebSocket error:', error);
        };
    }

    /**
     * 서버에 로그인 요청을 보냅니다.
     * @param username 사용자 이름
     * @param password 비밀번호
     */
    public login(username: string, password: string): void {
        this.savedPassword = password;
        this.sendJson(MessageType.LOGIN, { username, password });
    }

    /**
     * 재연결 시 사용할 비밀번호를 설정합니다.
     */
    public setAutoLogin(_username: string, password: string): void {
        this.savedPassword = password;
    }

    /**
     * 서버에 회원가입 요청을 보냅니다.
     * @param username 사용자 이름
     * @param password 비밀번호
     */
    public register(username: string, password: string): void {
        this.sendJson(MessageType.REGISTER, { username, password });
    }

    /**
     * 새로운 채팅방 생성을 요청합니다.
     * @param name 방 이름
     */
    public createRoom(name: string): void {
        this.sendJson(MessageType.CREATE_ROOM, { name });
    }

    /**
     * 특정 채팅방 입장을 요청합니다.
     * @param roomId 방 ID
     */
    public joinRoom(roomId: number): void {
        const currentUser = this.appState.getCurrentUser();
        if (!currentUser) {
            toast.show('로그인이 필요합니다.', ToastType.ERROR);
            return;
        }
        this.sendJson(MessageType.JOIN_ROOM, { roomId, userId: currentUser.UserId });
    }

    /**
     * 전체 채팅방 목록을 요청합니다.
     */
    public getRooms(): void {
        this.sendJson(MessageType.GET_ROOMS, {});
    }

    /**
     * 전체 사용자 목록을 요청합니다.
     */
    public getUsers(): void {
        this.sendJson(MessageType.GET_USERS, {});
    }

    /**
     * 현재 접속 중인 사용자 목록을 요청합니다.
     */
    public getLoginUsers(): void {
        this.sendJson(MessageType.GET_LOGIN_USERS, {});
    }

    /**
     * 채팅 메시지를 전송합니다.
     * @param roomId 방 ID
     * @param content 메시지 내용
     */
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

    /**
     * JSON 데이터를 서버로 전송합니다.
     * @param type 메시지 타입
     * @param payload 데이터 본문
     */
    private sendJson(type: MessageType, payload: any): void {
        if (this.socket && this.socket.readyState === WebSocket.OPEN) {
            const message = JSON.stringify({ type, payload });
            this.socket.send(message);
        } else {
            console.error('WebSocket is not open');
            toast.show('서버와 연결되어 있지 않습니다.', ToastType.ERROR);
        }
    }
}
