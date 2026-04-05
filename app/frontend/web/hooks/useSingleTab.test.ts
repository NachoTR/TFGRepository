import { describe, it, expect, vi, beforeEach, afterEach } from "vitest";
import { renderHook, act } from "@testing-library/react";
import { useSingleTab } from "./useSingleTab";

// ---------------------------------------------------------------------------
// crypto.randomUUID stub – jsdom may not implement it
// ---------------------------------------------------------------------------

let uuidCounter = 0;
beforeEach(() => {
    uuidCounter = 0;
    vi.spyOn(crypto, "randomUUID").mockImplementation(
        () => `tab-${++uuidCounter}` as `${string}-${string}-${string}-${string}-${string}`
    );
});

afterEach(() => {
    localStorage.clear();
    vi.restoreAllMocks();
});

// ---------------------------------------------------------------------------
// Tests
// ---------------------------------------------------------------------------

describe("useSingleTab", () => {
    const TAB_KEY = "activeTab";

    // -----------------------------------------------------------------------
    // First tab becomes active (not blocked)
    // -----------------------------------------------------------------------

    it("is not blocked when no other tab is active", () => {
        const { result } = renderHook(() => useSingleTab());

        expect(result.current).toBe(false);
    });

    it("sets itself as the active tab in localStorage", () => {
        renderHook(() => useSingleTab());

        expect(localStorage.getItem(TAB_KEY)).toBe("tab-1");
    });

    // -----------------------------------------------------------------------
    // Second tab is blocked
    // -----------------------------------------------------------------------

    it("is blocked when another tab already owns the key", () => {
        localStorage.setItem(TAB_KEY, "some-other-tab");

        const { result } = renderHook(() => useSingleTab());

        expect(result.current).toBe(true);
    });

    it("does not overwrite the existing active tab id in localStorage", () => {
        localStorage.setItem(TAB_KEY, "existing-tab");

        renderHook(() => useSingleTab());

        expect(localStorage.getItem(TAB_KEY)).toBe("existing-tab");
    });

    // -----------------------------------------------------------------------
    // Storage event: active tab released → blocked tab unblocks
    // -----------------------------------------------------------------------

    it("unblocks when the active tab releases control via storage event", () => {
        // Set up a different tab as active
        localStorage.setItem(TAB_KEY, "other-tab");
        const { result } = renderHook(() => useSingleTab());
        expect(result.current).toBe(true);

        // Simulate the other tab clearing the key and this tab claiming it
        act(() => {
            localStorage.setItem(TAB_KEY, "tab-1"); // this tab's id
            window.dispatchEvent(
                new StorageEvent("storage", { key: TAB_KEY, newValue: "tab-1" })
            );
        });

        expect(result.current).toBe(false);
    });

    it("stays blocked when another tab (not this one) claims the key", () => {
        localStorage.setItem(TAB_KEY, "other-tab");
        const { result } = renderHook(() => useSingleTab());

        act(() => {
            localStorage.setItem(TAB_KEY, "yet-another-tab");
            window.dispatchEvent(
                new StorageEvent("storage", { key: TAB_KEY, newValue: "yet-another-tab" })
            );
        });

        expect(result.current).toBe(true);
    });

    // -----------------------------------------------------------------------
    // beforeunload: active tab releases the key
    // -----------------------------------------------------------------------

    it("removes the tab key from localStorage on beforeunload if this tab is active", () => {
        renderHook(() => useSingleTab());
        expect(localStorage.getItem(TAB_KEY)).toBe("tab-1");

        act(() => {
            window.dispatchEvent(new Event("beforeunload"));
        });

        expect(localStorage.getItem(TAB_KEY)).toBeNull();
    });

    it("does not remove the key on beforeunload if this tab is NOT the active one", () => {
        localStorage.setItem(TAB_KEY, "other-tab");
        renderHook(() => useSingleTab());

        act(() => {
            window.dispatchEvent(new Event("beforeunload"));
        });

        // The key should still belong to the other tab
        expect(localStorage.getItem(TAB_KEY)).toBe("other-tab");
    });

    // -----------------------------------------------------------------------
    // Event listener cleanup on unmount
    // -----------------------------------------------------------------------

    it("removes storage event listener on unmount", () => {
        const removeEventListenerSpy = vi.spyOn(window, "removeEventListener");

        const { unmount } = renderHook(() => useSingleTab());
        unmount();

        const storageCleanup = removeEventListenerSpy.mock.calls.some(
            ([event]) => event === "storage"
        );
        expect(storageCleanup).toBe(true);
    });

    it("removes beforeunload event listener on unmount", () => {
        const removeEventListenerSpy = vi.spyOn(window, "removeEventListener");

        const { unmount } = renderHook(() => useSingleTab());
        unmount();

        const unloadCleanup = removeEventListenerSpy.mock.calls.some(
            ([event]) => event === "beforeunload"
        );
        expect(unloadCleanup).toBe(true);
    });
});