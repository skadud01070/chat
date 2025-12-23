import { WebSocketClient } from '../../client/WebSocketClient';
import { RoomList } from './RoomList';
import { UserList } from './UserList';
import { EventEmitter } from '../../utils/EventEmitter';

interface LobbyEvents {
    logout: void;
}

/**
 * 로그인 후 진입하는 로비 화면을 관리하는 컴포넌트입니다.
 * 방 목록 조회, 사용자 목록 조회, 로그아웃 기능을 포함합니다.
 */
export class Lobby extends EventEmitter<LobbyEvents> {
    private container: HTMLElement;
    private logoutButton: HTMLElement;
    private currentUserSpan: HTMLElement;
    private webSocketClient: WebSocketClient;

    constructor(webSocketClient: WebSocketClient) {
        super();
        this.webSocketClient = webSocketClient;
        this.container = document.getElementById('lobby-section')!;
        this.logoutButton = document.getElementById('logoutButton')!;
        this.currentUserSpan = document.getElementById('currentUser')!;

        new RoomList(webSocketClient);
        new UserList();

        this.setupEventListeners();
    }

    /**
     * 로비 내의 이벤트 리스너를 설정합니다.
     */
    private setupEventListeners(): void {
        this.logoutButton.addEventListener('click', () => {
            this.emit('logout', undefined);
        });
    }

    /**
     * 로비 화면을 표시하고 필요한 데이터를 서버에 요청합니다.
     * @param username 표시할 사용자 이름 (선택 사항)
     */
    public show(username?: string): void {
        this.container.classList.add('active');
        this.container.style.display = 'block';
        if (username) {
            this.currentUserSpan.textContent = username;
        } else {
            // 세션에서 사용자 이름 복구 시도
            const stored = sessionStorage.getItem('chat_username');
            if (stored) this.currentUserSpan.textContent = stored;
        }

        // 로비 진입 시 데이터 갱신
        this.webSocketClient.getRooms();
        this.webSocketClient.getUsers();
    }

    /**
     * 로비 화면을 숨깁니다.
     */
    public hide(): void {
        this.container.classList.remove('active');
        this.container.style.display = 'none';
    }
}
