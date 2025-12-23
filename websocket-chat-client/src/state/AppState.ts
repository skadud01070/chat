import { EventEmitter } from '../utils/EventEmitter';
import type { User, Room, Message } from '../types/models';

interface State {
    user: User | null;
    currentRoom: Room | null;
    rooms: Room[];
    users: User[];
    messages: Message[];
    isConnected: boolean;
}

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

    public static getInstance(): AppState {
        if (!AppState.instance) {
            AppState.instance = new AppState();
        }
        return AppState.instance;
    }

    getState(): Readonly<State> {
        return { ...this.state };
    }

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
