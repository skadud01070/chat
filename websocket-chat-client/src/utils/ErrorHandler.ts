import { toast, ToastType } from '../ui/components/Toast';

export const ErrorType = {
    NETWORK: 'NETWORK',
    VALIDATION: 'VALIDATION',
    AUTHENTICATION: 'AUTHENTICATION',
    SERVER: 'SERVER'
} as const;

export type ErrorType = typeof ErrorType[keyof typeof ErrorType];

export class AppError extends Error {
    public type: ErrorType;
    public details?: any;

    constructor(
        type: ErrorType,
        message: string,
        details?: any
    ) {
        super(message);
        this.name = 'AppError';
        this.type = type;
        this.details = details;
    }
}

export class ErrorHandler {
    static handle(error: Error | AppError | string): void {
        if (error instanceof AppError) {
            ErrorHandler.handleAppError(error);
        } else if (error instanceof Error) {
            ErrorHandler.handleUnknownError(error);
        } else {
            // String error
            toast.show(error, ToastType.ERROR);
        }
    }

    private static handleAppError(error: AppError): void {
        switch (error.type) {
            case ErrorType.NETWORK:
                toast.show('Network connection issue. Please check your internet.', ToastType.ERROR);
                break;
            case ErrorType.VALIDATION:
                toast.show(error.message, ToastType.WARNING);
                break;
            case ErrorType.AUTHENTICATION:
                toast.show('Authentication failed. Please login again.', ToastType.ERROR);
                break;
            case ErrorType.SERVER:
                toast.show(`Server Error: ${error.message}`, ToastType.ERROR);
                console.error('Server error details:', error.details);
                break;
        }
    }

    private static handleUnknownError(error: Error): void {
        console.error('Unexpected error:', error);
        toast.show('An unexpected error occurred.', ToastType.ERROR);
    }
}
