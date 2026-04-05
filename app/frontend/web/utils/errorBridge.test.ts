// Tests for errorBridge – triggerGlobalError.
import { describe, it, expect, vi, afterEach } from "vitest";
import { triggerGlobalError, setGlobalErrorHandler } from "./errorBridge";
import { HttpError } from "../api/apiClient";

describe("errorBridge – triggerGlobalError", () => {
    afterEach(() => {
        setGlobalErrorHandler(null);
        vi.restoreAllMocks();
    });

    it("calls the registered handler with the error", () => {
        const handler = vi.fn();
        setGlobalErrorHandler(handler);

        const error = new HttpError("oops", 500, "ERR_X");
        triggerGlobalError(error);

        expect(handler).toHaveBeenCalledWith(error);
    });

    it("deduplicates identical errorCodes within 2 seconds", () => {
        const handler = vi.fn();
        setGlobalErrorHandler(handler);

        const error = new HttpError("oops", 500, "ERR_DUPE");
        triggerGlobalError(error);
        triggerGlobalError(error);

        expect(handler).toHaveBeenCalledOnce();
    });

    it("calls handler again after 2 seconds for the same errorCode", async () => {
        vi.useFakeTimers();
        const handler = vi.fn();
        setGlobalErrorHandler(handler);

        const error = new HttpError("oops", 500, "ERR_TIME");
        triggerGlobalError(error);

        vi.advanceTimersByTime(2500);
        triggerGlobalError(error);

        expect(handler).toHaveBeenCalledTimes(2);
        vi.useRealTimers();
    });

    it("does nothing when no handler is registered", () => {
        // No handler set – should not throw
        expect(() =>
            triggerGlobalError(new HttpError("x", 400, "ERR_NOHANDLER"))
        ).not.toThrow();
    });
});