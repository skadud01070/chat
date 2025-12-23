import { WebSocketClient } from '../../client/WebSocketClient';
import { EventEmitter } from '../../utils/EventEmitter';
import { toast, ToastType } from './Toast';
import { Validator } from '../../utils/Validator';

interface AuthFormEvents {
    loginSuccess: void;
}

export class AuthForm extends EventEmitter<AuthFormEvents> {
    private container: HTMLElement;
    private loginButton: HTMLElement;
    private registerButton: HTMLElement;
    private usernameInput: HTMLInputElement;
    private passwordInput: HTMLInputElement;
    private webSocketClient: WebSocketClient;

    constructor(webSocketClient: WebSocketClient) {
        super();
        this.webSocketClient = webSocketClient;
        this.container = document.getElementById('auth-section')!;
        this.loginButton = document.getElementById('loginButton')!;
        this.registerButton = document.getElementById('registerButton')!;
        this.usernameInput = document.getElementById('usernameInput') as HTMLInputElement;
        this.passwordInput = document.getElementById('passwordInput') as HTMLInputElement;

        this.setupEventListeners();
    }

    private setupEventListeners(): void {
        this.loginButton.addEventListener('click', () => this.handleLogin());
        this.registerButton.addEventListener('click', () => this.handleRegister());

        this.usernameInput.addEventListener('keypress', (e) => {
            if (e.key === 'Enter') this.passwordInput.focus();
        });

        this.passwordInput.addEventListener('keypress', (e) => {
            if (e.key === 'Enter') this.handleLogin();
        });
    }

    private handleLogin(): void {
        const username = this.usernameInput.value.trim();
        const password = this.passwordInput.value.trim();

        const usernameValidation = Validator.validateUsername(username);
        if (!usernameValidation.isValid) {
            toast.show(usernameValidation.errors[0], ToastType.WARNING);
            return;
        }

        const passwordValidation = Validator.validatePassword(password);
        if (!passwordValidation.isValid) {
            toast.show(passwordValidation.errors[0], ToastType.WARNING);
            return;
        }

        sessionStorage.setItem('chat_username', username);
        sessionStorage.setItem('chat_password', password);
        this.webSocketClient.login(username, password);
    }

    private handleRegister(): void {
        const username = this.usernameInput.value.trim();
        const password = this.passwordInput.value.trim();

        const usernameValidation = Validator.validateUsername(username);
        if (!usernameValidation.isValid) {
            toast.show(usernameValidation.errors[0], ToastType.WARNING);
            return;
        }

        const passwordValidation = Validator.validatePassword(password);
        if (!passwordValidation.isValid) {
            toast.show(passwordValidation.errors[0], ToastType.WARNING);
            return;
        }

        this.webSocketClient.register(username, password);
    }

    public show(): void {
        this.container.style.display = 'block';
    }

    public hide(): void {
        this.container.style.display = 'none';
    }
}
