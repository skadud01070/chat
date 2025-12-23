import { describe, it, expect } from 'vitest';
import { Validator } from './Validator';

describe('Validator', () => {
    describe('validateUsername', () => {
        it('should accept valid username', () => {
            const result = Validator.validateUsername('user123');
            expect(result.isValid).toBe(true);
            expect(result.errors).toHaveLength(0);
        });

        it('should reject empty username', () => {
            const result = Validator.validateUsername('');
            expect(result.isValid).toBe(false);
            expect(result.errors).toContain('사용자 이름을 입력해주세요');
        });

        it('should reject username shorter than 3 characters', () => {
            const result = Validator.validateUsername('ab');
            expect(result.isValid).toBe(false);
            expect(result.errors).toContain('사용자 이름은 3자 이상이어야 합니다');
        });

        it('should reject username with special characters', () => {
            const result = Validator.validateUsername('user@123');
            expect(result.isValid).toBe(false);
            expect(result.errors).toContain('사용자 이름은 영문, 숫자, 언더바(_)만 가능합니다');
        });
    });

    describe('validatePassword', () => {
        it('should accept valid password', () => {
            const result = Validator.validatePassword('password123');
            expect(result.isValid).toBe(true);
        });

        it('should reject short password', () => {
            const result = Validator.validatePassword('12345');
            expect(result.isValid).toBe(false);
            expect(result.errors).toContain('비밀번호는 6자 이상이어야 합니다');
        });
    });

    describe('validateRoomName', () => {
        it('should accept valid room name', () => {
            const result = Validator.validateRoomName('General Room');
            expect(result.isValid).toBe(true);
        });

        it('should reject empty room name', () => {
            const result = Validator.validateRoomName('');
            expect(result.isValid).toBe(false);
        });
    });
});
