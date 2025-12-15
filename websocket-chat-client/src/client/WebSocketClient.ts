export class WebSocketClient {
    private socket: WebSocket | null = null;
    private url: string;

    constructor(url: string) {
        this.url = url;
    }

    public connect(): void {
        this.socket = new WebSocket(this.url);

        this.socket.onopen = () => {
            console.log('Connected to WebSocket server');
            this.addMessage('System', 'Connected to server');
        };

        this.socket.onmessage = (event) => {
            try {
                const data = JSON.parse(event.data);
                console.log('Received:', data);

                switch (data.type) {
                    case 'LOGIN_SUCCESS':
                        this.addMessage('System', data.payload);
                        document.getElementById('auth-section')!.style.display = 'none';
                        document.getElementById('chat-section')!.style.display = 'block';
                        break;
                    case 'REGISTER_SUCCESS':
                        this.addMessage('System', data.payload);
                        break;
                    case 'ERROR':
                        this.addMessage('Error', data.payload);
                        break;
                    default:
                        this.addMessage('Server', JSON.stringify(data));
                        break;
                }
            } catch (e) {
                console.log('Received raw:', event.data);
                this.addMessage('Server', event.data);
            }
        };

        this.socket.onclose = () => {
            console.log('Disconnected from WebSocket server');
            this.addMessage('System', 'Disconnected from server');
        };

        this.socket.onerror = (error) => {
            console.error('WebSocket error:', error);
            this.addMessage('System', 'Error occurred');
        };
    }

    public login(username: string, password: string): void {
        this.sendJson('LOGIN', { username, password });
    }

    public register(username: string, password: string): void {
        this.sendJson('REGISTER', { username, password });
    }

    public sendMessage(message: string): void {
        // For now, just send raw text as before, or update to JSON if ChatHandler expects it for chat
        // The current ChatHandler expects JSON with "type". 
        // We haven't implemented chat message handling in ChatHandler yet (only auth).
        // So let's send a dummy type for now or just raw text if we want to test echo? 
        // Wait, ChatHandler parses JSON. If it fails, it sends ERROR.
        // So we MUST send JSON.
        this.sendJson('CHAT', { message });
        this.addMessage('You', message);
    }

    private sendJson(type: string, payload: any): void {
        if (this.socket && this.socket.readyState === WebSocket.OPEN) {
            const message = JSON.stringify({ type, payload });
            this.socket.send(message);
        } else {
            console.error('WebSocket is not open');
            this.addMessage('System', 'Error: Connection not open');
        }
    }

    private addMessage(sender: string, text: string): void {
        const messagesDiv = document.getElementById('messages');
        if (messagesDiv) {
            const messageElement = document.createElement('div');
            messageElement.textContent = `${sender}: ${text}`;
            messagesDiv.appendChild(messageElement);
            messagesDiv.scrollTop = messagesDiv.scrollHeight;
        }
    }
}
