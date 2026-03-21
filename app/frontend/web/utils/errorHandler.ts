import { HttpError } from "../api/apiClient";

/**
 * Extract a safe message for UI
 */
export function getErrorMessage(error: unknown): string {
    if (error instanceof HttpError) {
        return error.message;
    }

    if (error instanceof Error) {
        return error.message;
    }

    return "Unexpected error";
}

/**
 * Global handler for errors (UI + logging)
 */
export function handleError(error: unknown) {
    const message = getErrorMessage(error);

    // Technical log
    console.error("Handled error:", error);

    // UI message
    alert(message);
}