export class Router {
    private showLogin: () => void;
    private showLobby: () => void;

    constructor(
        showLogin: () => void,
        showLobby: () => void
    ) {
        this.showLogin = showLogin;
        this.showLobby = showLobby;

        // 뒤로가기/앞으로가기 이벤트 감지
        window.addEventListener('popstate', () => this.handleRoute());
    }

    // 초기 라우팅 실행
    public init(): void {
        this.handleRoute();
    }

    // 페이지 이동 (URL 변경 + 화면 전환)
    public navigate(path: string, replace: boolean = false): void {
        if (replace) {
            history.replaceState(null, '', path);
        } else {
            history.pushState(null, '', path);
        }
        this.handleRoute();
    }

    // 현재 URL에 따라 화면 전환 로직 수행
    private handleRoute(): void {
        const path = window.location.pathname;
        const isLoggedIn = !!sessionStorage.getItem('chat_username');

        console.log(`[Router] Path: ${path}, LoggedIn: ${isLoggedIn}`);

        // 1. 로비 접근
        if (path === '/lobby') {
            if (!isLoggedIn) {
                alert('로그인이 필요한 서비스입니다.');
                this.navigate('/', true); // 로그인 화면으로 리다이렉트
                return;
            }
            this.showLobby();
        }
        // 2. 로그인 페이지 접근 (기본 경로 포함)
        else if (path === '/') {
            this.navigate('/login', true);
        }
        else if (path === '/login') {
            if (isLoggedIn) {
                this.navigate('/lobby', true); // 로비로 리다이렉트
                return;
            }
            this.showLogin();
        }
        // 3. 그 외 경로는 로그인 화면으로
        else {
            this.navigate('/', true);
        }
    }
}
