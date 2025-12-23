import { EventEmitter } from '../utils/EventEmitter';
import type { User, Room, Message } from '../types/models';

/**
 * 애플리케이션의 전체 상태를 관리하는 인터페이스
 */
interface State {
    /** 현재 로그인한 사용자 정보 */
    user: User | null;
    /** 현재 입장한 채팅방 정보 */
    currentRoom: Room | null;
    /** 전체 채팅방 목록 */
    rooms: Room[];
    /** 전체 사용자 목록 */
    users: User[];
    /** 현재 채팅방의 메시지 목록 */
    messages: Message[];
    /** 서버 연결 여부 */
    isConnected: boolean;
}

/**
 * 애플리케이션의 중앙 집중식 상태 관리를 담당하는 싱글톤 클래스입니다.
 * 상태 변경 시 'stateChanged' 이벤트를 발생시킵니다.
 */
export class AppState extends EventEmitter<{ stateChanged: Partial<State> }> {
    private state: State = {
        user: null,
        currentRoom: null,
        rooms: [],
        users: [],
        messages: [],
        isConnected: false
    };

    private static instance: AppState;

    private constructor() {
        super();
    }

    /**
     * AppState의 싱글톤 인스턴스를 반환합니다.
     */
    public static getInstance(): AppState {
        if (!AppState.instance) {
            AppState.instance = new AppState();
        }
        return AppState.instance;
    }

    /**
     * 현재 상태의 읽기 전용 복사본을 반환합니다.
     */
    getState(): Readonly<State> {
        return { ...this.state };
    }

    /**
     * 상태를 업데이트하고 변경된 부분을 이벤트로 알립니다.
     * @param updates 업데이트할 상태의 부분 집합
     */
    setState(updates: Partial<State>): void {
        this.state = { ...this.state, ...updates };
        this.emit('stateChanged', updates);
    }

    // Helper getters
    getCurrentUser(): User | null { return this.state.user; }
    getCurrentRoom(): Room | null { return this.state.currentRoom; }
    getRooms(): Room[] { return [...this.state.rooms]; }
    getMessages(): Message[] { return [...this.state.messages]; }
}
