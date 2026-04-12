import { describe, it, expect, vi, beforeEach, afterEach } from "vitest";
import { renderHook, act, waitFor } from "@testing-library/react";
import React, { type ReactNode } from "react";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { UserProvider } from "./UserProvider";
import { useUser } from "./useUser";

// ---------------------------------------------------------------------------
// Mock the API module at the module level (required for ES modules).
// vi.spyOn cannot intercept ES module exports at runtime; vi.mock hoists
// the factory and replaces the module before any import runs.
// ---------------------------------------------------------------------------

const mockGetUserById = vi.fn();
const mockUpdateUser = vi.fn();

vi.mock("../../api/users", () => ({
    getUserById: (...args: any[]) => mockGetUserById(...args),
    updateUser: (...args: any[]) => mockUpdateUser(...args),
}));

// ---------------------------------------------------------------------------
// Helpers
// ---------------------------------------------------------------------------

function makeQueryClient() {
    return new QueryClient({
        defaultOptions: {
            queries: { retry: false },
            mutations: { retry: false } as any,
        },
    });
}

function makeWrapper(queryClient: QueryClient) {
    return function Wrapper({ children }: { children: ReactNode }) {
        return (
            <QueryClientProvider client={queryClient}>
                <UserProvider>{children}</UserProvider>
            </QueryClientProvider>
        );
    };
}

// ---------------------------------------------------------------------------
// Tests
// ---------------------------------------------------------------------------

describe("UserProvider", () => {
    beforeEach(() => {
        localStorage.clear();
        mockGetUserById.mockResolvedValue(null);
        mockUpdateUser.mockResolvedValue(undefined);
    });

    afterEach(() => vi.clearAllMocks());

    // -----------------------------------------------------------------------
    // Initial state from localStorage
    // -----------------------------------------------------------------------

    it("reads userId from localStorage on mount", () => {
        localStorage.setItem("userId", "stored-user");
        const { result } = renderHook(() => useUser(), { wrapper: makeWrapper(makeQueryClient()) });
        expect(result.current.userId).toBe("stored-user");
    });

    it("userId is null when localStorage has no entry", () => {
        const { result } = renderHook(() => useUser(), { wrapper: makeWrapper(makeQueryClient()) });
        expect(result.current.userId).toBeNull();
    });

    it("reads preferredLanguage 'en' from localStorage", () => {
        localStorage.setItem("preferredLanguage", "en");
        const { result } = renderHook(() => useUser(), { wrapper: makeWrapper(makeQueryClient()) });
        expect(result.current.preferredLanguage).toBe("en");
    });

    it("defaults to 'es' when preferredLanguage is not stored", () => {
        const { result } = renderHook(() => useUser(), { wrapper: makeWrapper(makeQueryClient()) });
        expect(result.current.preferredLanguage).toBe("es");
    });

    // -----------------------------------------------------------------------
    // setUserId – localStorage sync
    // -----------------------------------------------------------------------

    it("stores userId in localStorage when set", async () => {
        const { result } = renderHook(() => useUser(), { wrapper: makeWrapper(makeQueryClient()) });
        act(() => result.current.setUserId("new-user"));
        await waitFor(() => expect(localStorage.getItem("userId")).toBe("new-user"));
    });

    it("removes userId from localStorage when set to null", async () => {
        localStorage.setItem("userId", "existing");
        const { result } = renderHook(() => useUser(), { wrapper: makeWrapper(makeQueryClient()) });
        act(() => result.current.setUserId(null));
        await waitFor(() => expect(localStorage.getItem("userId")).toBeNull());
    });

    // -----------------------------------------------------------------------
    // setPreferredLanguage – localStorage sync
    // -----------------------------------------------------------------------

    it("stores preferredLanguage in localStorage when changed", async () => {
        const { result } = renderHook(() => useUser(), { wrapper: makeWrapper(makeQueryClient()) });
        act(() => result.current.setPreferredLanguage("en"));
        await waitFor(() => expect(localStorage.getItem("preferredLanguage")).toBe("en"));
    });

    // -----------------------------------------------------------------------
    // User validation
    // -----------------------------------------------------------------------

    it("clears userId when getUserById returns null (user not found in DB)", async () => {
        localStorage.setItem("userId", "ghost-user");
        mockGetUserById.mockResolvedValue(null);
        const { result } = renderHook(() => useUser(), { wrapper: makeWrapper(makeQueryClient()) });
        await waitFor(() => expect(result.current.userId).toBeNull());
    });

    it("keeps userId when getUserById returns a user object", async () => {
        localStorage.setItem("userId", "valid-user");
        mockGetUserById.mockResolvedValue({ id: "valid-user" });
        const { result } = renderHook(() => useUser(), { wrapper: makeWrapper(makeQueryClient()) });
        await waitFor(() => expect(result.current.isValidatingUser).toBe(false));
        expect(result.current.userId).toBe("valid-user");
    });

    it("does not call getUserById when userId is null", () => {
        renderHook(() => useUser(), { wrapper: makeWrapper(makeQueryClient()) });
        expect(mockGetUserById).not.toHaveBeenCalled();
    });

    // -----------------------------------------------------------------------
    // Cross-tab storage events
    // -----------------------------------------------------------------------

    it("updates userId when another tab changes it via storage event", async () => {
        const { result } = renderHook(() => useUser(), { wrapper: makeWrapper(makeQueryClient()) });
        act(() => {
            window.dispatchEvent(new StorageEvent("storage", { key: "userId", newValue: "from-other-tab" }));
        });
        await waitFor(() => expect(result.current.userId).toBe("from-other-tab"));
    });

    it("updates preferredLanguage when another tab changes it via storage event", async () => {
        const { result } = renderHook(() => useUser(), { wrapper: makeWrapper(makeQueryClient()) });
        act(() => {
            window.dispatchEvent(new StorageEvent("storage", { key: "preferredLanguage", newValue: "en" }));
        });
        await waitFor(() => expect(result.current.preferredLanguage).toBe("en"));
    });
});

// ---------------------------------------------------------------------------
// useUser – outside provider guard
// ---------------------------------------------------------------------------

describe("useUser outside UserProvider", () => {
    it("throws when called outside a UserProvider", () => {
        vi.spyOn(console, "error").mockImplementation(() => { });
        expect(() => renderHook(() => useUser())).toThrow("useUser must be used within UserProvider");
    });
});