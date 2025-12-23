export interface ValidationResult {
    isValid: boolean;
    errors: string[];
}

export class Validator {
    static validateUsername(username: string): ValidationResult {
        const errors: string[] = [];

        if (!username || username.trim().length === 0) {
            errors.push('사용자 이름을 입력해주세요');
        } else {
            if (username.length < 3) {
                errors.push('사용자 이름은 3자 이상이어야 합니다');
            }
            if (username.length > 20) {
                errors.push('사용자 이름은 20자 이하여야 합니다');
            }
            if (!/^[a-zA-Z0-9_]+$/.test(username)) {
                errors.push('사용자 이름은 영문, 숫자, 언더바(_)만 가능합니다');
            }
        }

        return { isValid: errors.length === 0, errors };
    }

    static validatePassword(password: string): ValidationResult {
        const errors: string[] = [];

        if (!password || password.length === 0) {
            errors.push('비밀번호를 입력해주세요');
        } else {
            if (password.length < 6) {
                errors.push('비밀번호는 6자 이상이어야 합니다');
            }
            if (password.length > 50) {
                errors.push('비밀번호는 50자 이하여야 합니다');
            }
        }

        return { isValid: errors.length === 0, errors };
    }

    static validateRoomName(name: string): ValidationResult {
        const errors: string[] = [];

        if (!name || name.trim().length === 0) {
            errors.push('방 이름을 입력해주세요');
        } else {
            if (name.length > 50) {
                errors.push('방 이름은 50자 이하여야 합니다');
            }
        }

        return { isValid: errors.length === 0, errors };
    }

    static validateMessage(message: string): ValidationResult {
        const errors: string[] = [];

        if (!message || message.trim().length === 0) {
            errors.push('메시지를 입력해주세요');
        } else {
            if (message.length > 500) {
                errors.push('메시지는 500자 이하여야 합니다');
            }
        }

        return { isValid: errors.length === 0, errors };
    }
}
