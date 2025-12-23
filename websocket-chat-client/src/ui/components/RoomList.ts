import { WebSocketClient } from '../../client/WebSocketClient';
import type { Room } from '../../types/models';
import { AppState } from '../../state/AppState';
import { toast, ToastType } from './Toast';
import { Validator } from '../../utils/Validator';

/**
 * 로비에서 채팅방 목록을 표시하고 방 생성/입장을 관리하는 컴포넌트입니다.
 */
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

    /**
     * 방 생성 및 입장 버튼 이벤트를 설정합니다.
     */
    private setupEventListeners(): void {
        this.createRoomButton.addEventListener('click', () => this.handleCreateRoom());
        this.joinRoomButton.addEventListener('click', () => this.handleJoinRoom());
    }

    /**
     * AppState의 변경을 감지하여 방 목록을 갱신합니다.
     */
    private setupStateListeners(): void {
        this.appState.on('stateChanged', (state) => {
            if (state.rooms) {
                this.displayRoomsList(state.rooms);
            }
        });
    }

    /**
     * 새로운 방 생성을 서버에 요청합니다.
     */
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

    /**
     * 방 ID를 입력하여 방 입장을 서버에 요청합니다.
     */
    private handleJoinRoom(): void {
        const roomId = parseInt(this.roomIdInput.value.trim());
        if (isNaN(roomId)) {
            toast.show('방 ID는 숫자여야 합니다.', ToastType.WARNING);
            return;
        }
        this.webSocketClient.joinRoom(roomId);
        this.roomIdInput.value = '';
    }

    /**
     * 서버로부터 받은 방 목록을 화면에 렌더링합니다.
     * 변경된 부분만 업데이트하여 성능을 최적화합니다.
     * @param rooms 방 목록 데이터
     */
    private displayRoomsList(rooms: Room[]): void {
        const existingRoomElements = Array.from(this.createdRoomsList.children) as HTMLElement[];
        const existingRoomIds = new Set(
            existingRoomElements
                .map(el => el.dataset.roomId)
                .filter(id => id !== undefined)
        );

        if (rooms.length === 0) {
            this.createdRoomsList.innerHTML = '';
            const li = document.createElement('li');
            li.textContent = '생성된 방이 없습니다.';
            li.className = 'empty-list';
            this.createdRoomsList.appendChild(li);
            return;
        }

        // 빈 목록 메시지 제거
        const emptyMsg = this.createdRoomsList.querySelector('.empty-list');
        if (emptyMsg) emptyMsg.remove();

        // 새로운 방 추가 및 기존 방 정보 업데이트
        rooms.forEach(room => {
            if (!existingRoomIds.has(room.RoomId.toString())) {
                this.addRoomToList(room);
            } else {
                const el = existingRoomElements.find(e => e.dataset.roomId === room.RoomId.toString());
                if (el) {
                    const newText = this.getRoomDisplayText(room);
                    if (el.textContent !== newText) {
                        el.textContent = newText;
                    }
                }
            }
        });

        // 삭제된 방 제거
        existingRoomElements.forEach(el => {
            const roomId = el.dataset.roomId;
            if (roomId && !rooms.some(r => r.RoomId.toString() === roomId)) {
                el.remove();
            }
        });
    }

    /**
     * 방 목록에 표시될 텍스트를 생성합니다.
     * @param room 방 정보
     */
    private getRoomDisplayText(room: Room): string {
        const roomInfo = `${room.RoomId}: ${room.Name}`;
        let participantInfo = '';

        if (room.ParticipantCount > 0) {
            if (room.Participants && room.Participants.length > 0) {
                participantInfo = `(${room.Participants.join(', ')})`;
            } else {
                participantInfo = `(${room.ParticipantCount}명 접속 중)`;
            }
        }
        return `${roomInfo} ${participantInfo}`;
    }

    /**
     * 단일 방 항목을 목록에 추가합니다.
     * @param room 방 정보
     */
    private addRoomToList(room: Room): void {
        const li = document.createElement('li');
        li.className = 'room-item';
        li.textContent = this.getRoomDisplayText(room);
        li.dataset.roomId = room.RoomId.toString();
        li.onclick = () => this.webSocketClient.joinRoom(room.RoomId);
        this.createdRoomsList.appendChild(li);
    }
}
