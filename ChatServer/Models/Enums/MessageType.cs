namespace ChatServer.Models.Enums
{
    public enum MessageType
    {
        LOGIN,
        LOGIN_SUCCESS,
        REGISTER,
        REGISTER_SUCCESS,
        CREATE_ROOM,
        ROOM_CREATED,
        JOIN_ROOM,
        JOIN_SUCCESS,
        SEND_MESSAGE,
        NEW_MESSAGE,
        RECENT_MESSAGES,
        GET_ROOMS,
        ROOMS_LIST,
        GET_USERS,
        USERS_LIST,
        GET_LOGIN_USERS,
        LOGIN_USERS_LIST,
        ERROR
    }
}
