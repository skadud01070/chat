// User, Room, Message 인터페이스 정의
export interface User {
    UserId: number;
    Username: string;
    CreatedAt?: string;
}

export interface Room {
    RoomId: number;
    Name: string;
    ParticipantCount: number;
    Participants?: string[];
}

export interface Message {
    MessageId?: number;
    Username: string;
    Content: string;
    SentAt?: string;
}

//export const = 가볍고, 제어 가능하며, 프로토콜에 안전
export const MessageType = {
    LOGIN: 'LOGIN',
    LOGIN_SUCCESS: 'LOGIN_SUCCESS',
    REGISTER: 'REGISTER',
    REGISTER_SUCCESS: 'REGISTER_SUCCESS',
    CREATE_ROOM: 'CREATE_ROOM',
    ROOM_CREATED: 'ROOM_CREATED',
    JOIN_ROOM: 'JOIN_ROOM',
    JOIN_SUCCESS: 'JOIN_SUCCESS',
    SEND_MESSAGE: 'SEND_MESSAGE',
    NEW_MESSAGE: 'NEW_MESSAGE',
    RECENT_MESSAGES: 'RECENT_MESSAGES',
    GET_ROOMS: 'GET_ROOMS',
    ROOMS_LIST: 'ROOMS_LIST',
    GET_USERS: 'GET_USERS',
    USERS_LIST: 'USERS_LIST',
    GET_LOGIN_USERS: 'GET_LOGIN_USERS',
    LOGIN_USERS_LIST: 'LOGIN_USERS_LIST',
    ERROR: 'ERROR'
} as const;

export type MessageType = typeof MessageType[keyof typeof MessageType];

export interface WebSocketMessage {
    type: MessageType;
    payload: any; // Phase 2에서 구체화
}
