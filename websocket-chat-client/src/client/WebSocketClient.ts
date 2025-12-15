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
            this.addMessage('Connected to server');
        };

        this.socket.onmessage = (event) => {
            console.log('Received:', event.data);
            this.addMessage(`Server: ${event.data}`);
        };

        this.socket.onclose = () => {
            console.log('Disconnected from WebSocket server');
            this.addMessage('Disconnected from server');
        };

        this.socket.onerror = (error) => {
            console.error('WebSocket error:', error);
            this.addMessage('Error occurred');
        };
    }

    public sendMessage(message: string): void {
        if (this.socket && this.socket.readyState === WebSocket.OPEN) {
            this.socket.send(message);
            this.addMessage(`You: ${message}`);
        } else {
            console.error('WebSocket is not open');
            this.addMessage('Error: Connection not open');
        }
    }

    private addMessage(text: string): void {
        const messagesDiv = document.getElementById('messages');
        if (messagesDiv) {
            const messageElement = document.createElement('div');
            messageElement.textContent = text;
            messagesDiv.appendChild(messageElement);
            messagesDiv.scrollTop = messagesDiv.scrollHeight;
        }
    }
}
