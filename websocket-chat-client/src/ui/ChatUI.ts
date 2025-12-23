import { WebSocketClient } from '../client/WebSocketClient';
import { Router } from './Router';

/**
 * ChatUI 클래스
 * 책임: 채팅 애플리케이션의 모든 UI 관리 (DOM 조작, 이벤트 처리, 화면 전환)
 */
export class ChatUI {
    private webSocketClient: WebSocketClient;
    private router!: Router;
    private currentRoomId: number | null = null;

    //dom 요소
    private authSection!: HTMLElement;
    private lobbySection!: HTMLElement;
    private chatSection!: HTMLElement;

    private loginButton!: HTMLElement;
    private registerButton!: HTMLElement;
    private usernameInput!: HTMLInputElement;
    private passwordInput!: HTMLInputElement;

    private createRoomButton!: HTMLElement;
    private roomNameInput!: HTMLInputElement;
    private joinRoomButton!: HTMLElement;
    private roomIdInput!: HTMLInputElement;
    private createdRoomsList!: HTMLElement
    private usersList!: HTMLElement;
    private loginUsersList!: HTMLElement;
    private logoutButton!: HTMLElement;

    private sendButton!: HTMLElement;
    private messageInput!: HTMLInputElement;
    private leaveButton!: HTMLElement;
    private messagesDiv!: HTMLElement;

    constructor(webSocketClient: WebSocketClient) {
        this.webSocketClient = webSocketClient;
        this.initializeElements();
        this.setupEventListeners();
        this.setupWebSocketCallbacks();

        this.router = new Router(
            () => this.showLogin(),
            () => this.showLobby()
        );
        this.router.init();

        // 자동 로그인 체크
        this.checkAutoLogin();
    }

    // Router에서 호출할 화면 전환 메서드
    private showLogin(): void {
        this.authSection.style.display = 'block';
        this.lobbySection.style.display = 'none';
        this.chatSection.style.display = 'none';
    }

    private showLobby(): void {
        this.authSection.style.display = 'none';
        this.lobbySection.style.display = 'block';
        this.chatSection.style.display = 'none';

        // 로비 데이터 로딩
        const username = sessionStorage.getItem('chat_username');
        if (username) {
            document.getElementById('currentUser')!.textContent = username;
            this.webSocketClient.getRooms();
            this.webSocketClient.getUsers();
        }
    }

    private checkAutoLogin(): void {
        const savedUser = sessionStorage.getItem('chat_username');
        const savedPass = sessionStorage.getItem('chat_password');

        if (savedUser && savedPass) {
            this.webSocketClient.setAutoLogin(savedUser, savedPass);
        }
    }


    /**
     * DOM 요소 초기화
     * 책임: 모든 필요한 DOM 요소의 참조를 가져옴
     */
    private initializeElements(): void {
        this.authSection = document.getElementById('auth-section')!;
        this.lobbySection = document.getElementById('lobby-section')!;
        this.chatSection = document.getElementById('chat-section')!;

        this.loginButton = document.getElementById('loginButton')!;
        this.registerButton = document.getElementById('registerButton')!;
        this.usernameInput = document.getElementById('usernameInput') as HTMLInputElement;
        this.passwordInput = document.getElementById('passwordInput') as HTMLInputElement;

        this.createRoomButton = document.getElementById('createRoomButton')!;
        this.roomNameInput = document.getElementById('roomNameInput') as HTMLInputElement;
        this.joinRoomButton = document.getElementById('joinRoomButton')!;
        this.roomIdInput = document.getElementById('roomIdInput') as HTMLInputElement;
        this.createdRoomsList = document.getElementById('createdRoomsList')!;
        this.usersList = document.getElementById('usersList')!;
        this.loginUsersList = document.getElementById('loginUsersList')!;
        this.logoutButton = document.getElementById('logoutButton')!;

        this.sendButton = document.getElementById('sendButton')!;
        this.messageInput = document.getElementById('messageInput') as HTMLInputElement;
        this.leaveButton = document.getElementById('leaveButton')!;
        this.messagesDiv = document.getElementById('messages')!;

    }

    /**
    * 이벤트 리스너 설정
    * 책임: 모든 사용자 입력 이벤트를 핸들러에 연결
    */
    private setupEventListeners(): void {
        // 로그인/회원가입
        this.loginButton.addEventListener('click', () => this.handleLogin());
        this.registerButton.addEventListener('click', () => this.handleRegister());

        // Username 입력창에서 Enter 누르면 Password로 포커스 이동
        this.usernameInput.addEventListener('keypress', (e) => {
            if (e.key === 'Enter') {
                this.passwordInput.focus();  // Password 입력창으로 이동
            }
        });

        // Password 입력창에서 Enter 누르면 로그인 실행
        this.passwordInput.addEventListener('keypress', (e) => {
            if (e.key === 'Enter') {
                this.handleLogin();
            }
        });

        // 방 생성/입장
        this.createRoomButton.addEventListener('click', () => this.handleCreateRoom());
        this.joinRoomButton.addEventListener('click', () => this.handleJoinRoom());

        // 메시지 전송
        this.sendButton.addEventListener('click', () => this.handleSendMessage());
        this.messageInput.addEventListener('keypress', (e) => {
            if (e.key == 'Enter') {
                this.handleSendMessage();
            }
        });

        // 방 떠나기
        this.leaveButton.addEventListener('click', () => this.handleLeaveRoom());

        this.logoutButton.addEventListener('click', () => this.handleLogout());
    }

    /**
     * WebSocket 콜백 연결
     * 책임: WebSocketClient의 이벤트를 UI 업데이트 메서드에 연결
     */
    private setupWebSocketCallbacks(): void {
        this.webSocketClient.onLoginSuccess = (_username) => {
            // this.showLobbySection(username);
            this.router.navigate('/lobby');
        };

        this.webSocketClient.onRoomCreated = (room) => {
            this.addRoomToList(room);
            alert(`Room Created: ${room.Name} (ID: ${room.RoomId})`);
        };

        this.webSocketClient.onJoinSuccess = (roomId) => {
            this.showChatSection(roomId);
        };

        this.webSocketClient.onNewMessage = (message) => {
            this.addMessageToUI(message.username, message.content);
        };

        this.webSocketClient.onRecentMessages = (messages) => {
            [...messages].reverse().forEach(message => {
                this.addMessageToUI(message.Username, message.Content);
            });
        };

        this.webSocketClient.onRoomsList = (rooms) => {
            this.displayRoomsList(rooms);
        };

        this.webSocketClient.onUsersList = (users) => {
            this.displayUsersList(users);
        }
    }

    // ========== 화면 전환 메서드 ==========

    /**
     * 로비 화면 표시
     * 책임: 로그인 성공 후 로비 화면으로 전환
     */
    private showLobbySection(username: string): void {
        document.getElementById('currentUser')!.textContent = username;
        this.authSection.style.display = 'none';
        this.lobbySection.style.display = 'block';

        console.log('Requesting rooms list...');
        this.webSocketClient.getRooms();
        this.webSocketClient.getUsers();
    }

    private displayRoomsList(rooms: any[]): void {
        console.log('displayRoomsList called with:', rooms);
        this.createdRoomsList.innerHTML = '';

        if (rooms.length === 0) {
            const li = document.createElement('li');
            li.textContent = 'No rooms created yet';
            li.style.color = 'grey';
            this.createdRoomsList.appendChild(li);
            return;
        }
        rooms.forEach(room => {
            console.log('Adding room to list:', room);
            this.addRoomToList(room);
        });
    }

    private displayUsersList(users: any[]): void {
        this.usersList.innerHTML = '';

        users.forEach((user) => {
            const li = document.createElement('li');
            li.textContent = `${user.Username} ID: ${user.UserId}`;
            li.style.padding = '5px';
            this.usersList.appendChild(li);
        });
    }

    private displayLoginUsersList(users: any[]): void {
        this.loginUsersList.innerHTML = '';

        users.forEach((user) => {
            const li = document.createElement('li');
            li.textContent = `${user.Username} ID: ${user.UserId}`;
            li.style.padding = '5px';
            this.loginUsersList.appendChild(li);
        });
    }

    /**
     * 채팅방 화면 표시
     * 책임: 방 입장 성공 후 채팅 화면으로 전환
     */
    private showChatSection(roomId: number): void {
        this.currentRoomId = roomId;
        document.getElementById('currentRoomId')!.textContent = roomId.toString();
        this.lobbySection.style.display = 'none';
        this.chatSection.style.display = 'block';
        this.clearMessages();
    }

    // ========== UI 업데이트 메서드 ==========

    /**
     * 메시지를 UI에 추가
     * 책임: 새로운 메시지를 화면에 표시하고 스크롤 조정
     */
    private addMessageToUI(sender: string, text: string): void {
        const messageElement = document.createElement('div');
        messageElement.textContent = `${sender}: ${text}`;
        messageElement.style.color = 'black';
        messageElement.style.padding = '5px';
        messageElement.style.borderBottom = '1px solid #eee';
        this.messagesDiv.appendChild(messageElement);
        this.messagesDiv.scrollTop = this.messagesDiv.scrollHeight;
    }

    /**
     * 생성된 방을 목록에 추가
     * 책임: 방 생성 후 클릭 가능한 방 항목을 목록에 추가
     */
    private addRoomToList(room: any): void {
        const li = document.createElement('li');

        const roomInfo = `${room.RoomId}: ${room.Name}`;

        let participantInfo = '';
        if (room.ParticipantCount > 0) {
            if (room.Participants && room.Participants.length > 0) {
                participantInfo = `(${room.Participants.join(', ')})`;
            }
            else {
                participantInfo = `(${room.ParticipantCount} participants)`;
            }
        }

        li.textContent = `${roomInfo} ${participantInfo}`;
        li.style.cursor = 'pointer';
        li.onclick = () => {
            this.webSocketClient.joinRoom(room.RoomId);
        };
        this.createdRoomsList.appendChild(li);
    }

    /**
     * 생성된 방을 목록에 추가
     * 책임: 방 생성 후 클릭 가능한 방 항목을 목록에 추가
     */
    private clearMessages(): void {
        this.messagesDiv.innerHTML = '';
    }

    // ========== 이벤트 핸들러 ==========

    /**
     * 로그인 처리
     * 책임: 사용자 입력을 검증하고 WebSocketClient에 로그인 요청
     */
    private handleLogin(): void {
        const username = this.usernameInput.value.trim();
        const password = this.passwordInput.value.trim();
        if (!username || !password) {
            alert('Username and password are required');
            return;
        }

        // 세션 스토리지에 저장
        sessionStorage.setItem('chat_username', username);
        sessionStorage.setItem('chat_password', password);
        this.webSocketClient.login(username, password);
    }


    /**
     * 회원가입 처리
     * 책임: 사용자 입력을 검증하고 WebSocketClient에 회원가입 요청
     */
    private handleRegister(): void {
        const username = this.usernameInput.value.trim();
        const password = this.passwordInput.value.trim();
        if (!username || !password) {
            alert('Username and password are required');
            return;
        }
        this.webSocketClient.register(username, password);
    }

    /**
    * 방 생성 처리
    * 책임: 방 이름을 검증하고 WebSocketClient에 방 생성 요청
    */
    private handleCreateRoom(): void {
        const name = this.roomNameInput.value.trim();
        if (!name) {
            alert('Room name is required');
            return;
        }
        this.webSocketClient.createRoom(name);
    }

    /**
     * 방 입장 처리
     * 책임: 방 ID를 검증하고 WebSocketClient에 방 입장 요청
     */
    private handleJoinRoom(): void {
        const roomId = parseInt(this.roomIdInput.value.trim());
        if (isNaN(roomId)) {
            alert('Room ID must be a number');
            return;
        }
        this.webSocketClient.joinRoom(roomId);
    }

    /**
     * 메시지 전송 처리
     * 책임: 메시지를 검증하고 WebSocketClient에 전송 요청 후 입력창 초기화
     */
    private handleSendMessage(): void {
        const message = this.messageInput.value.trim();
        if (!message || !this.currentRoomId) {
            alert('Message is required');
            return;
        }
        this.webSocketClient.sendMessage(this.currentRoomId, message);
        this.messageInput.value = '';
    }

    /**
     * 방 떠나기 처리
     * 책임: WebSocketClient에 방 떠나기 요청
     */
    private handleLeaveRoom(): void {
        this.chatSection.style.display = 'none';
        this.lobbySection.style.display = 'block';
        this.currentRoomId = null;
        this.clearMessages();

        this.webSocketClient.getRooms();
        this.webSocketClient.getUsers();
    }

    private handleLogout(): void {
        sessionStorage.removeItem('chat_username');
        sessionStorage.removeItem('chat_password');

        window.location.reload();
    }

}