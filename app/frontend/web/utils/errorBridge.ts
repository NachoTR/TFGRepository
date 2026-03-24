let handler: ((error: unknown) => void) | null = null;

export function setGlobalErrorHandler(fn: typeof handler) {
    handler = fn;
}

export function triggerGlobalError(error: unknown) {
    handler?.(error);
}