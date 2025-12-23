import { WebSocketClient } from '../../client/WebSocketClient';
import { RoomList } from './RoomList';
import { UserList } from './UserList';
import { EventEmitter } from '../../utils/EventEmitter';

interface LobbyEvents {
    logout: void;
}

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

    private setupEventListeners(): void {
        this.logoutButton.addEventListener('click', () => {
            this.emit('logout', undefined);
        });
    }

    public show(username?: string): void {
        this.container.style.display = 'block';
        if (username) {
            this.currentUserSpan.textContent = username;
        } else {
            // Try to get from session if not provided
            const stored = sessionStorage.getItem('chat_username');
            if (stored) this.currentUserSpan.textContent = stored;
        }

        // Refresh data when showing lobby
        this.webSocketClient.getRooms();
        this.webSocketClient.getUsers();
    }

    public hide(): void {
        this.container.style.display = 'none';
    }
}
