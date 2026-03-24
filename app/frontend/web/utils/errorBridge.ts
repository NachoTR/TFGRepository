import { HttpError } from "../api/apiClient";

let handler: ((error: unknown) => void) | null = null;
let lastErrorTime = 0;
let lastErrorCode = ''

export function setGlobalErrorHandler(fn: typeof handler) {
    handler = fn;
}

export function triggerGlobalError(error: unknown) {

    let errorCode = '';

    if (error instanceof HttpError && error.errorCode) {
        errorCode = error.errorCode;
    } else if (error instanceof Error) {

        errorCode = error.name || 'UNKNOWN_ERROR';
    } else {
        errorCode = 'UNKNOWN_ERROR';
    }

    const now = Date.now();


    if (now - lastErrorTime < 2000 && lastErrorCode === errorCode) {
        return;
    }

    lastErrorTime = now;
    lastErrorCode = errorCode;


    if (handler) {
        handler(error);
    }

}