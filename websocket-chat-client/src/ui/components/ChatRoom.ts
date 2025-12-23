import { WebSocketClient } from '../../client/WebSocketClient';
import { EventEmitter } from '../../utils/EventEmitter';
import { AppState } from '../../state/AppState';
import { toast, ToastType } from './Toast';
import { Validator } from '../../utils/Validator';

interface ChatRoomEvents {
    leave: void;
}

/**
 * 특정 채팅방 내부의 UI와 메시지 송수신을 관리하는 컴포넌트입니다.
 */
export class ChatRoom extends EventEmitter<ChatRoomEvents> {
    private container: HTMLElement;
    private sendButton: HTMLElement;
    private messageInput: HTMLInputElement;
    private leaveButton: HTMLElement;
    private messagesDiv: HTMLElement;
    private currentRoomIdSpan: HTMLElement;
    private webSocketClient: WebSocketClient;
    private appState: AppState;

    constructor(webSocketClient: WebSocketClient) {
        super();
        this.webSocketClient = webSocketClient;
        this.appState = AppState.getInstance();
        this.container = document.getElementById('chat-section')!;
        this.sendButton = document.getElementById('sendButton')!;
        this.messageInput = document.getElementById('messageInput') as HTMLInputElement;
        this.leaveButton = document.getElementById('leaveButton')!;
        this.messagesDiv = document.getElementById('messages')!;
        this.currentRoomIdSpan = document.getElementById('currentRoomId')!;

        this.setupEventListeners();
        this.setupStateListeners();
    }

    /**
     * 메시지 전송 및 방 퇴장 버튼 이벤트를 설정합니다.
     */
    private setupEventListeners(): void {
        this.sendButton.addEventListener('click', () => this.handleSendMessage());
        this.messageInput.addEventListener('keypress', (e) => {
            if (e.key === 'Enter') this.handleSendMessage();
        });
        this.leaveButton.addEventListener('click', () => this.handleLeaveRoom());
    }

    /**
     * AppState의 변경을 감지하여 메시지 목록 및 현재 방 정보를 갱신합니다.
     */
    private setupStateListeners(): void {
        this.appState.on('stateChanged', (state) => {
            if (state.messages) {
                this.refreshMessages();
            }
            if (state.currentRoom) {
                this.currentRoomIdSpan.textContent = state.currentRoom.RoomId.toString();
            }
        });
    }

    /**
     * 입력된 메시지를 검증한 후 서버로 전송합니다.
     */
    private handleSendMessage(): void {
        const message = this.messageInput.value.trim();
        const currentRoom = this.appState.getCurrentRoom();

        const validation = Validator.validateMessage(message);
        if (!validation.isValid) {
            toast.show(validation.errors[0], ToastType.WARNING);
            return;
        }

        if (!currentRoom) {
            toast.show('채팅방 정보가 없습니다.', ToastType.WARNING);
            return;
        }

        this.webSocketClient.sendMessage(currentRoom.RoomId, message);
        this.messageInput.value = '';
    }

    /**
     * 현재 채팅방에서 퇴장하고 로비로 이동합니다.
     */
    private handleLeaveRoom(): void {
        this.appState.setState({ currentRoom: null, messages: [] });
        this.emit('leave', undefined);
    }

    /**
     * AppState의 메시지 목록을 바탕으로 전체 메시지 창을 다시 그립니다.
     */
    private refreshMessages(): void {
        this.messagesDiv.innerHTML = '';
        const messages = this.appState.getMessages();
        messages.forEach(msg => {
            this.addMessageToUI(msg.Username, msg.Content);
        });
    }

    /**
     * 단일 메시지를 UI에 추가하고 스크롤을 하단으로 이동시킵니다.
     * @param sender 보낸 사람 이름
     * @param text 메시지 내용
     */
    private addMessageToUI(sender: string, text: string): void {
        const messageElement = document.createElement('div');
        messageElement.className = 'message';
        messageElement.textContent = `${sender}: ${text}`;
        this.messagesDiv.appendChild(messageElement);
        this.messagesDiv.scrollTop = this.messagesDiv.scrollHeight;
    }

    /**
     * 채팅방 화면을 표시합니다.
     */
    public show(): void {
        this.container.classList.add('active');
        this.container.style.display = 'block';
    }

    /**
     * 채팅방 화면을 숨깁니다.
     */
    public hide(): void {
        this.container.classList.remove('active');
        this.container.style.display = 'none';
    }
}
