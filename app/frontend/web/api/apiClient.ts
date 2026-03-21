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
        this.status = status;
        this.errorCode = errorCode;
        this.traceId = traceId;
    }
}

export async function apiFetch<T>(
    url: string,
    options?: RequestInit
): Promise<T> {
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

        throw new HttpError(
            errorBody?.description || "Unexpected error",
            response.status,
            errorBody?.errorCode,
            errorBody?.traceId
        );
    }

    // Important: some endpoints might return 204 No Content, so we need to handle that case
    if (response.status === 204) {
        return null as T;
    }

    return response.json();
}