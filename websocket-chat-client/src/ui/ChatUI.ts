import { WebSocketClient } from '../client/WebSocketClient';
import { Router } from './Router';
import { AuthForm } from './components/AuthForm';
import { Lobby } from './components/Lobby';
import { ChatRoom } from './components/ChatRoom';
import { AppState } from '../state/AppState';

/**
 * 애플리케이션의 전체 UI 흐름을 조율하는 메인 UI 클래스입니다.
 * 각 컴포넌트 간의 상호작용 및 상태 변화에 따른 화면 전환을 관리합니다.
 */
export class ChatUI {
    private router: Router;
    private appState: AppState;

    private authForm: AuthForm;
    private lobby: Lobby;
    private chatRoom: ChatRoom;

    constructor(webSocketClient: WebSocketClient) {
        this.appState = AppState.getInstance();

        // 컴포넌트 초기화
        this.authForm = new AuthForm(webSocketClient);
        this.lobby = new Lobby(webSocketClient);
        this.chatRoom = new ChatRoom(webSocketClient);

        // 라우터 초기화 (화면 전환 콜백 전달)
        this.router = new Router(
            () => this.showLogin(),
            () => this.showLobby()
        );

        this.setupComponentListeners();
        this.setupStateListeners();

        // 초기 경로 설정
        this.router.init();
    }

    /**
     * 컴포넌트에서 발생하는 이벤트를 구독합니다.
     */
    private setupComponentListeners(): void {
        // 로비에서 로그아웃 시 세션 정리 및 페이지 새로고침
        this.lobby.on('logout', () => {
            sessionStorage.removeItem('chat_username');
            sessionStorage.removeItem('chat_password');
            this.appState.setState({ user: null });
            this.router.navigate('/login', true);
            window.location.reload();
        });

        // 채팅방에서 퇴장 시 로비 화면 표시
        this.chatRoom.on('leave', () => {
            this.chatRoom.hide();
            this.lobby.show();
        });
    }

    /**
     * AppState의 변경을 감지하여 UI를 자동으로 전환합니다.
     */
    private setupStateListeners(): void {
        this.appState.on('stateChanged', (state) => {
            // 로그인 성공 시 로비로 이동
            if (state.user && !state.currentRoom) {
                const path = window.location.pathname;
                if (path === '/' || path === '/login') {
                    this.router.navigate('/lobby');
                }
            }

            // 채팅방 입장 성공 시 채팅방 화면 표시
            if (state.currentRoom) {
                this.lobby.hide();
                this.chatRoom.show();
            }
        });
    }

    /**
     * 로그인 화면을 표시합니다. (Router 콜백)
     */
    private showLogin(): void {
        this.lobby.hide();
        this.chatRoom.hide();
        this.authForm.show();
    }

    /**
     * 로비 화면을 표시합니다. (Router 콜백)
     */
    private showLobby(): void {
        this.authForm.hide();
        this.chatRoom.hide();
        this.lobby.show();
    }
}