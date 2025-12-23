/**
 * 비동기 작업 중 사용자에게 시각적 피드백을 제공하는 로딩 스피너 컴포넌트입니다.
 */
export class LoadingSpinner {
    private spinner: HTMLElement;

    constructor() {
        this.spinner = document.createElement('div');
        this.spinner.className = 'loading-spinner';
        this.spinner.innerHTML = '<div class="spinner"></div>';
    }

    /**
     * 지정된 컨테이너 내부에 스피너를 표시합니다.
     * @param container 스피너를 추가할 부모 요소
     */
    show(container: HTMLElement): void {
        container.appendChild(this.spinner);
    }

    /**
     * 표시 중인 스피너를 제거합니다.
     */
    hide(): void {
        this.spinner.remove();
    }
}
