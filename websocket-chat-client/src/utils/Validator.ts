export interface ValidationResult {
    isValid: boolean;
    errors: string[];
}

export class Validator {
    static validateUsername(username: string): ValidationResult {
        const errors: string[] = [];

        if (!username || username.trim().length === 0) {
            errors.push('Username is required');
        }
        if (username.length < 3) {
            errors.push('Username must be at least 3 characters');
        }
        if (username.length > 20) {
            errors.push('Username must be at most 20 characters');
        }
        if (!/^[a-zA-Z0-9_]+$/.test(username)) {
            errors.push('Username can only contain letters, numbers, and underscores');
        }

        return { isValid: errors.length === 0, errors };
    }

    static validatePassword(password: string): ValidationResult {
        const errors: string[] = [];

        if (!password || password.length === 0) {
            errors.push('Password is required');
        }
        if (password.length < 6) {
            errors.push('Password must be at least 6 characters');
        }
        if (password.length > 50) {
            errors.push('Password must be at most 50 characters');
        }

        return { isValid: errors.length === 0, errors };
    }

    static validateRoomName(name: string): ValidationResult {
        const errors: string[] = [];

        if (!name || name.trim().length === 0) {
            errors.push('Room name is required');
        }
        if (name.length > 50) {
            errors.push('Room name must be at most 50 characters');
        }

        return { isValid: errors.length === 0, errors };
    }

    static validateMessage(message: string): ValidationResult {
        const errors: string[] = [];

        if (!message || message.trim().length === 0) {
            errors.push('Message is required');
        }
        if (message.length > 500) {
            errors.push('Message must be at most 500 characters');
        }

        return { isValid: errors.length === 0, errors };
    }
}
