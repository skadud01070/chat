import { WebSocketClient } from '../../client/WebSocketClient';
import type { Room } from '../../types/models';
import { AppState } from '../../state/AppState';
import { toast, ToastType } from './Toast';
import { Validator } from '../../utils/Validator';

export class RoomList {
    private createRoomButton: HTMLElement;
    private roomNameInput: HTMLInputElement;
    private joinRoomButton: HTMLElement;
    private roomIdInput: HTMLInputElement;
    private createdRoomsList: HTMLElement;
    private webSocketClient: WebSocketClient;
    private appState: AppState;

    constructor(webSocketClient: WebSocketClient) {
        this.webSocketClient = webSocketClient;
        this.appState = AppState.getInstance();
        this.createRoomButton = document.getElementById('createRoomButton')!;
        this.roomNameInput = document.getElementById('roomNameInput') as HTMLInputElement;
        this.joinRoomButton = document.getElementById('joinRoomButton')!;
        this.roomIdInput = document.getElementById('roomIdInput') as HTMLInputElement;
        this.createdRoomsList = document.getElementById('createdRoomsList')!;

        this.setupEventListeners();
        this.setupStateListeners();
    }

    private setupEventListeners(): void {
        this.createRoomButton.addEventListener('click', () => this.handleCreateRoom());
        this.joinRoomButton.addEventListener('click', () => this.handleJoinRoom());
    }

    private setupStateListeners(): void {
        this.appState.on('stateChanged', (state) => {
            if (state.rooms) {
                this.displayRoomsList(state.rooms);
            }
        });
    }

    private handleCreateRoom(): void {
        const name = this.roomNameInput.value.trim();

        const validation = Validator.validateRoomName(name);
        if (!validation.isValid) {
            toast.show(validation.errors[0], ToastType.WARNING);
            return;
        }

        this.webSocketClient.createRoom(name);
        this.roomNameInput.value = '';
    }

    private handleJoinRoom(): void {
        const roomId = parseInt(this.roomIdInput.value.trim());
        if (isNaN(roomId)) {
            toast.show('Room ID must be a number', ToastType.WARNING);
            return;
        }
        this.webSocketClient.joinRoom(roomId);
        this.roomIdInput.value = '';
    }

    private displayRoomsList(rooms: Room[]): void {
        this.createdRoomsList.innerHTML = '';
        if (rooms.length === 0) {
            const li = document.createElement('li');
            li.textContent = 'No rooms created yet';
            li.style.color = 'grey';
            this.createdRoomsList.appendChild(li);
            return;
        }
        rooms.forEach(room => this.addRoomToList(room));
    }

    private addRoomToList(room: Room): void {
        const li = document.createElement('li');
        const roomInfo = `${room.RoomId}: ${room.Name}`;
        let participantInfo = '';

        if (room.ParticipantCount > 0) {
            if (room.Participants && room.Participants.length > 0) {
                participantInfo = `(${room.Participants.join(', ')})`;
            } else {
                participantInfo = `(${room.ParticipantCount} participants)`;
            }
        }

        li.textContent = `${roomInfo} ${participantInfo}`;
        li.style.cursor = 'pointer';
        li.onclick = () => this.webSocketClient.joinRoom(room.RoomId);
        this.createdRoomsList.appendChild(li);
    }
}
