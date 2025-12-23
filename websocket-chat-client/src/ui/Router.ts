/**
 * 클라이언트 사이드 라우팅을 관리하는 클래스입니다.
 * URL 경로에 따라 로그인 화면 또는 로비 화면으로의 전환을 제어합니다.
 */
export class Router {
    private showLogin: () => void;
    private showLobby: () => void;

    constructor(
        showLogin: () => void,
        showLobby: () => void
    ) {
        this.showLogin = showLogin;
        this.showLobby = showLobby;

        // 브라우저의 뒤로가기/앞으로가기 이벤트 감지
        window.addEventListener('popstate', () => this.handleRoute());
    }

    /**
     * 초기 라우팅을 실행합니다. 현재 URL에 맞는 화면을 표시합니다.
     */
    public init(): void {
        this.handleRoute();
    }

    /**
     * 지정된 경로로 이동하고 화면을 전환합니다.
     * @param path 이동할 경로 (예: '/lobby', '/login')
     * @param replace 히스토리를 대체할지 여부
     */
    public navigate(path: string, replace: boolean = false): void {
        if (replace) {
            history.replaceState(null, '', path);
        } else {
            history.pushState(null, '', path);
        }
        this.handleRoute();
    }

    /**
     * 현재 URL 경로와 로그인 상태를 확인하여 적절한 화면 전환 콜백을 호출합니다.
     */
    private handleRoute(): void {
        const path = window.location.pathname;
        const isLoggedIn = !!sessionStorage.getItem('chat_username');

        console.log(`[Router] Path: ${path}, LoggedIn: ${isLoggedIn}`);

        // 1. 로비 접근 시도
        if (path === '/lobby') {
            if (!isLoggedIn) {
                this.navigate('/login', true);
                return;
            }
            this.showLobby();
        }
        // 2. 로그인 페이지 접근
        else if (path === '/') {
            this.navigate('/login', true);
        }
        else if (path === '/login') {
            if (isLoggedIn) {
                this.navigate('/lobby', true);
                return;
            }
            this.showLogin();
        }
        // 3. 정의되지 않은 경로는 로그인 화면으로 리다이렉트
        else {
            this.navigate('/login', true);
        }
    }
}
