import type { User } from '../../types/models';
import { AppState } from '../../state/AppState';

export class UserList {
    private usersList: HTMLElement;
    private appState: AppState;

    constructor() {
        this.appState = AppState.getInstance();
        this.usersList = document.getElementById('usersList')!;

        this.setupStateListeners();
    }

    private setupStateListeners(): void {
        this.appState.on('stateChanged', (state) => {
            if (state.users) {
                this.displayUsers(this.usersList, state.users);
            }
        });
    }

    private displayUsers(element: HTMLElement, users: User[]): void {
        element.innerHTML = '';
        users.forEach((user) => {
            const li = document.createElement('li');
            li.textContent = `${user.Username} ID: ${user.UserId}`;
            li.style.padding = '5px';
            element.appendChild(li);
        });
    }
}
