/**
 * 토스트 알림의 타입을 정의합니다.
 */
export const ToastType = {
  INFO: 'info',
  SUCCESS: 'success',
  WARNING: 'warning',
  ERROR: 'error'
} as const;

export type ToastType = typeof ToastType[keyof typeof ToastType];

/**
 * 화면에 토스트 알림을 표시하고 관리하는 클래스입니다.
 */
export class ToastManager {
  private container: HTMLElement;

  constructor() {
    // 토스트를 담을 컨테이너 생성 및 추가
    let existingContainer = document.getElementById('toast-container');
    if (existingContainer) {
      this.container = existingContainer;
    } else {
      this.container = document.createElement('div');
      this.container.id = 'toast-container';
      document.body.appendChild(this.container);
    }
  }

  /**
   * 새로운 토스트 알림을 화면에 표시합니다.
   * @param message 표시할 메시지
   * @param type 알림 타입 (INFO, SUCCESS, WARNING, ERROR)
   * @param duration 표시 시간 (밀리초)
   */
  show(message: string, type: ToastType = ToastType.INFO, duration: number = 3000): void {
    const toastElement = document.createElement('div');
    toastElement.className = `toast toast-${type}`;
    toastElement.textContent = message;
    this.container.appendChild(toastElement);

    // 애니메이션을 위해 리플로우 강제 발생
    toastElement.offsetHeight;
    toastElement.classList.add('show');

    // 지정된 시간 후 제거
    setTimeout(() => {
      toastElement.classList.remove('show');
      toastElement.classList.add('fade-out');
      setTimeout(() => toastElement.remove(), 300);
    }, duration);
  }
}

/**
 * 전역적으로 사용할 수 있는 ToastManager 인스턴스입니다.
 */
export const toast = new ToastManager();
