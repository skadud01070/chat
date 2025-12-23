import { WebSocketClient } from '../../client/WebSocketClient';
import { EventEmitter } from '../../utils/EventEmitter';
import { AppState } from '../../state/AppState';
import { toast, ToastType } from './Toast';
import { Validator } from '../../utils/Validator';

interface ChatRoomEvents {
    leave: void;
}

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

    private setupEventListeners(): void {
        this.sendButton.addEventListener('click', () => this.handleSendMessage());
        this.messageInput.addEventListener('keypress', (e) => {
            if (e.key === 'Enter') this.handleSendMessage();
        });
        this.leaveButton.addEventListener('click', () => this.handleLeaveRoom());
    }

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

    private handleSendMessage(): void {
        const message = this.messageInput.value.trim();
        const currentRoom = this.appState.getCurrentRoom();

        const validation = Validator.validateMessage(message);
        if (!validation.isValid) {
            toast.show(validation.errors[0], ToastType.WARNING);
            return;
        }

        if (!currentRoom) {
            toast.show('You are not in a room', ToastType.WARNING);
            return;
        }

        this.webSocketClient.sendMessage(currentRoom.RoomId, message);
        this.messageInput.value = '';
    }

    private handleLeaveRoom(): void {
        this.appState.setState({ currentRoom: null, messages: [] });
        this.emit('leave', undefined);
    }

    private refreshMessages(): void {
        this.messagesDiv.innerHTML = '';
        const messages = this.appState.getMessages();
        messages.forEach(msg => {
            this.addMessageToUI(msg.Username, msg.Content);
        });
    }

    private addMessageToUI(sender: string, text: string): void {
        const messageElement = document.createElement('div');
        messageElement.textContent = `${sender}: ${text}`;
        messageElement.style.color = 'black';
        messageElement.style.padding = '5px';
        messageElement.style.borderBottom = '1px solid #eee';
        this.messagesDiv.appendChild(messageElement);
        this.messagesDiv.scrollTop = this.messagesDiv.scrollHeight;
    }

    public show(): void {
        this.container.style.display = 'block';
        // Messages are refreshed via state change
    }

    public hide(): void {
        this.container.style.display = 'none';
    }
}
