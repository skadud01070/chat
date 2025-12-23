import type { User } from '../../types/models';
import { AppState } from '../../state/AppState';

/**
 * 로비에서 전체 사용자 목록을 표시하는 컴포넌트입니다.
 */
export class UserList {
    private usersList: HTMLElement;
    private appState: AppState;

    constructor() {
        this.appState = AppState.getInstance();
        this.usersList = document.getElementById('usersList')!;

        this.setupStateListeners();
    }

    /**
     * AppState의 변경을 감지하여 사용자 목록을 갱신합니다.
     */
    private setupStateListeners(): void {
        this.appState.on('stateChanged', (state) => {
            if (state.users) {
                this.displayUsers(this.usersList, state.users);
            }
        });
    }

    /**
     * 사용자 목록을 화면에 렌더링합니다.
     * @param element 렌더링할 대상 DOM 요소
     * @param users 사용자 목록 데이터
     */
    private displayUsers(element: HTMLElement, users: User[]): void {
        element.innerHTML = '';
        users.forEach((user) => {
            const li = document.createElement('li');
            li.className = 'user-item';
            li.textContent = `${user.Username} (ID: ${user.UserId})`;
            element.appendChild(li);
        });
    }
}
