import { describe, it, expect, vi, beforeEach, afterEach } from "vitest";
import { apiFetch, HttpError, setApiErrorHandler, _resetErrorState } from "./apiClient";

// ---------------------------------------------------------------------------
// Helpers
// ---------------------------------------------------------------------------

function okResponse(body: unknown, status = 200) {
    return new Response(JSON.stringify(body), {
        status,
        headers: { "Content-Type": "application/json" },
    });
}

function errorResponse(status: number, body: Record<string, unknown> = {}) {
    return new Response(JSON.stringify(body), {
        status,
        headers: { "Content-Type": "application/json" },
    });
}

// ---------------------------------------------------------------------------
// Tests
// ---------------------------------------------------------------------------

describe("apiFetch", () => {
    beforeEach(() => {
        _resetErrorState();
        vi.spyOn(globalThis, "fetch");
        setApiErrorHandler(null as any);
    });

    afterEach(() => {
        vi.restoreAllMocks();
    });

    // -----------------------------------------------------------------------
    // Happy path
    // -----------------------------------------------------------------------

    it("returns parsed JSON on 200 OK", async () => {
        vi.mocked(fetch).mockResolvedValue(okResponse({ foo: "bar" }));

        const result = await apiFetch<{ foo: string }>("/test");

        expect(result).toEqual({ foo: "bar" });
    });

    it("returns null on 204 No Content", async () => {
        vi.mocked(fetch).mockResolvedValue(new Response(null, { status: 204 }));

        const result = await apiFetch<null>("/test");

        expect(result).toBeNull();
    });

    it("sends Content-Type: application/json header", async () => {
        vi.mocked(fetch).mockResolvedValue(okResponse({}));

        await apiFetch("/test");

        const [, options] = vi.mocked(fetch).mock.calls[0];
        expect((options?.headers as Record<string, string>)["Content-Type"]).toBe(
            "application/json"
        );
    });

    it("merges extra headers passed by the caller", async () => {
        vi.mocked(fetch).mockResolvedValue(okResponse({}));

        await apiFetch("/test", { headers: { "X-Custom": "value" } });

        const [, options] = vi.mocked(fetch).mock.calls[0];
        expect((options?.headers as Record<string, string>)["X-Custom"]).toBe("value");
    });

    // -----------------------------------------------------------------------
    // Error responses
    // -----------------------------------------------------------------------

    it("throws HttpError with correct status on non-OK response", async () => {
        vi.mocked(fetch).mockResolvedValue(errorResponse(404, { description: "Not found" }));

        await expect(apiFetch("/test")).rejects.toMatchObject({
            name: "HttpError",
            status: 404,
        });
    });

    it("uses errorCode from response body when available", async () => {
        vi.mocked(fetch).mockResolvedValue(
            errorResponse(400, { errorCode: "SURVEY_NOT_FOUND", description: "Survey not found" })
        );

        await expect(apiFetch("/test")).rejects.toMatchObject({
            errorCode: "SURVEY_NOT_FOUND",
        });
    });

    it("uses description from response body as error message", async () => {
        vi.mocked(fetch).mockResolvedValue(
            errorResponse(500, { description: "Something blew up" })
        );

        await expect(apiFetch("/test")).rejects.toMatchObject({
            message: "Something blew up",
        });
    });

    it("falls back to 'Unexpected error' when description is missing", async () => {
        vi.mocked(fetch).mockResolvedValue(errorResponse(500, {}));

        await expect(apiFetch("/test")).rejects.toMatchObject({
            message: "Unexpected error",
        });
    });

    // -----------------------------------------------------------------------
    // Network errors
    // -----------------------------------------------------------------------

    it("wraps network errors in HttpError with status 0", async () => {
        vi.mocked(fetch).mockRejectedValue(new Error("Failed to fetch"));

        await expect(apiFetch("/test")).rejects.toMatchObject({
            name: "HttpError",
            status: 0,
            errorCode: "NETWORK_ERROR",
        });
    });

    it("preserves the original message in network HttpError", async () => {
        vi.mocked(fetch).mockRejectedValue(new Error("ERR_CONNECTION_REFUSED"));

        await expect(apiFetch("/test")).rejects.toMatchObject({
            message: "ERR_CONNECTION_REFUSED",
        });
    });

    // -----------------------------------------------------------------------
    // Global error handler
    // -----------------------------------------------------------------------

    it("invokes the global error handler on HTTP error", async () => {
        const handler = vi.fn();
        setApiErrorHandler(handler);
        vi.mocked(fetch).mockResolvedValue(errorResponse(500, {}));

        await expect(apiFetch("/test")).rejects.toThrow();

        expect(handler).toHaveBeenCalledOnce();
        expect(handler.mock.calls[0][0]).toBeInstanceOf(HttpError);
    });

    it("invokes the global error handler on network error", async () => {
        const handler = vi.fn();
        setApiErrorHandler(handler);
        vi.mocked(fetch).mockRejectedValue(new Error("offline"));

        await expect(apiFetch("/test")).rejects.toThrow();

        expect(handler).toHaveBeenCalledOnce();
    });

    it("deduplicates handler calls for the same errorCode within 2 seconds", async () => {
        const dateSpy = vi.spyOn(Date, "now").mockReturnValue(1000);
        const handler = vi.fn();
        setApiErrorHandler(handler);

        vi.mocked(fetch)
            .mockResolvedValueOnce(errorResponse(400, { errorCode: "DUPE_CODE" }))
            .mockResolvedValueOnce(errorResponse(400, { errorCode: "DUPE_CODE" }));

        await expect(apiFetch("/test")).rejects.toThrow();
        await expect(apiFetch("/test")).rejects.toThrow();

        expect(handler).toHaveBeenCalledOnce();

        dateSpy.mockRestore();
    });

    it("calls handler again when errorCode differs", async () => {
        const handler = vi.fn();
        setApiErrorHandler(handler);

        vi.mocked(fetch)
            .mockResolvedValueOnce(errorResponse(400, { errorCode: "ERR_A" }))
            .mockResolvedValueOnce(errorResponse(500, { errorCode: "ERR_B" }));

        await expect(apiFetch("/test")).rejects.toThrow();
        await expect(apiFetch("/test")).rejects.toThrow();

        expect(handler).toHaveBeenCalledTimes(2);
    });
});

// ---------------------------------------------------------------------------
// HttpError class
// ---------------------------------------------------------------------------

describe("HttpError", () => {
    it("has name HttpError", () => {
        const e = new HttpError("oops", 400);
        expect(e.name).toBe("HttpError");
    });

    it("stores status, errorCode and traceId", () => {
        const e = new HttpError("msg", 422, "VALIDATION_ERROR", "trace-123");
        expect(e.status).toBe(422);
        expect(e.errorCode).toBe("VALIDATION_ERROR");
        expect(e.traceId).toBe("trace-123");
    });

    it("is an instance of Error", () => {
        expect(new HttpError("x", 0)).toBeInstanceOf(Error);
    });
});