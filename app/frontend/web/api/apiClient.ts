const API_BASE: string = import.meta.env.VITE_API_BASE ?? "http://localhost:5000/api/v1";

export type ApiError = {
    title?: string;
    description?: string;
    errorCode?: string;
    traceId?: string;
};

export class HttpError extends Error {
    status: number;
    errorCode?: string;
    traceId?: string;

    constructor(
        message: string,
        status: number,
        errorCode?: string,
        traceId?: string
    ) {
        super(message);
        this.name = 'HttpError';
        this.status = status;
        this.errorCode = errorCode;
        this.traceId = traceId;
    }
}

let globalErrorHandler: ((error: unknown) => void) | null = null;

export function setApiErrorHandler(handler: (error: unknown) => void) {
    globalErrorHandler = handler;
}

let lastHandledErrorCode = '';
let lastHandledErrorTime = 0;

export function _resetErrorState() {
    lastHandledErrorCode = '';
    lastHandledErrorTime = 0;
}

function getErrorCodeFromStatus(status: number): string {
    if (status === 400) return "BAD_REQUEST";
    if (status === 404) return "NOT_FOUND";
    if (status === 500) return "SERVER_ERROR";
    return "UNKNOWN_ERROR";
}

export async function apiFetch<T>(
    url: string,
    options?: RequestInit
): Promise<T> {
    try {
        const response = await fetch(`${API_BASE}${url}`, {
            headers: {
                "Content-Type": "application/json",
                ...(options?.headers || {}),
            },
            ...options,
        });

        if (!response.ok) {
            let errorBody: ApiError | null = null;

            try {
                errorBody = await response.json();
            } catch {
                // fallback if backend fails
            }

            const errorCode = errorBody?.errorCode || getErrorCodeFromStatus(response.status);
            const error = new HttpError(
                errorBody?.description || "Unexpected error",
                response.status,
                errorBody?.errorCode,
                errorBody?.traceId
            );


            const now = Date.now();
            if (globalErrorHandler &&
                (now - lastHandledErrorTime > 2000 || lastHandledErrorCode !== errorCode)) {

                lastHandledErrorCode = errorCode;
                lastHandledErrorTime = now;
                globalErrorHandler(error);
            }
            
            throw error;
        }

        // Important: some endpoints might return 204 No Content, so we need to handle that case
        if (response.status === 204) {
            return null as T;
        }

        return response.json();

    } catch (error) {
        // If its Http error already, don't wrap it again, just rethrow
        if (error instanceof HttpError) {
            throw error;
        }
        // If its another error (like network error), wrap it in HttpError with a generic message and status 0
        const networkError = new HttpError(
            error instanceof Error ? error.message : "Network error",
            0,
            "NETWORK_ERROR"
        );

        if (globalErrorHandler) {
            globalErrorHandler(networkError);
        }

        throw networkError;
    }
}
