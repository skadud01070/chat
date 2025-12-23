import { WebSocketClient } from '../../client/WebSocketClient';
import { EventEmitter } from '../../utils/EventEmitter';
import { toast, ToastType } from './Toast';
import { Validator } from '../../utils/Validator';

interface AuthFormEvents {
    loginSuccess: void;
}

/**
 * 사용자 인증(로그인 및 회원가입)을 담당하는 UI 컴포넌트입니다.
 */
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

    /**
     * 버튼 클릭 및 키 입력 이벤트를 설정합니다.
     */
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

    /**
     * 로그인 요청을 처리합니다. 입력값 검증 후 서버로 전송합니다.
     */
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

    /**
     * 회원가입 요청을 처리합니다. 입력값 검증 후 서버로 전송합니다.
     */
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

    /**
     * 인증 섹션을 화면에 표시합니다.
     */
    public show(): void {
        this.container.classList.add('active');
        this.container.style.display = 'block';
    }

    /**
     * 인증 섹션을 화면에서 숨깁니다.
     */
    public hide(): void {
        this.container.classList.remove('active');
        this.container.style.display = 'none';
    }
}
