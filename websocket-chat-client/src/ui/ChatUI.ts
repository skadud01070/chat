import { WebSocketClient } from '../client/WebSocketClient';
import { Router } from './Router';
import { AuthForm } from './components/AuthForm';
import { Lobby } from './components/Lobby';
import { ChatRoom } from './components/ChatRoom';
import { AppState } from '../state/AppState';

export class ChatUI {
    private router: Router;
    private appState: AppState;

    private authForm: AuthForm;
    private lobby: Lobby;
    private chatRoom: ChatRoom;

    constructor(webSocketClient: WebSocketClient) {
        this.appState = AppState.getInstance();

        // Initialize Components
        this.authForm = new AuthForm(webSocketClient);
        this.lobby = new Lobby(webSocketClient);
        this.chatRoom = new ChatRoom(webSocketClient);

        // Initialize Router
        this.router = new Router(
            () => this.showLogin(),
            () => this.showLobby()
        );

        this.setupComponentListeners();
        this.setupStateListeners();

        // Initial Route
        this.router.init();
    }

    private setupComponentListeners(): void {
        // Lobby Logout -> Router
        this.lobby.on('logout', () => {
            sessionStorage.removeItem('chat_username');
            sessionStorage.removeItem('chat_password');
            this.appState.setState({ user: null });
            this.router.navigate('/', true);
            window.location.reload();
        });

        // ChatRoom Leave -> Show Lobby
        this.chatRoom.on('leave', () => {
            this.chatRoom.hide();
            this.lobby.show();
        });
    }

    private setupStateListeners(): void {
        this.appState.on('stateChanged', (state) => {
            // Login Success -> Navigate to Lobby
            if (state.user && !state.currentRoom) {
                const path = window.location.pathname;
                if (path === '/' || path === '/login') {
                    this.router.navigate('/lobby');
                }
            }

            // Join Room Success -> Show ChatRoom
            if (state.currentRoom) {
                this.lobby.hide();
                this.chatRoom.show();
            }
        });
    }

    // Router Callbacks
    private showLogin(): void {
        this.lobby.hide();
        this.chatRoom.hide();
        this.authForm.show();
    }

    private showLobby(): void {
        this.authForm.hide();
        this.chatRoom.hide();
        this.lobby.show();
    }
}