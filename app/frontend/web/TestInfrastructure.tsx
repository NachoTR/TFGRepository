
// Shared helpers, mocks and wrapper factories used across all frontend test files.
// Import what you need from here rather than repeating setup in every file.

import React, { type ReactNode } from "react";
import { render, type RenderOptions } from "@testing-library/react";
import { MemoryRouter, type MemoryRouterProps } from "react-router-dom";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { vi } from "vitest";
import { UserContext, type UserContextType } from "context/user/UserContext";

// ---------------------------------------------------------------------------
// Default mock user context values
// ---------------------------------------------------------------------------

export const DEFAULT_USER_CONTEXT: UserContextType = {
    userId: "test-user-id",
    setUserId: vi.fn(),
    preferredLanguage: "es",
    setPreferredLanguage: vi.fn(),
    isValidatingUser: false,
};

// ---------------------------------------------------------------------------
// QueryClient factory — fresh instance per test to avoid state bleed
// ---------------------------------------------------------------------------

export function makeQueryClient() {
    return new QueryClient({
        defaultOptions: {
            queries: { retry: false },
            mutations: { retry: false } as any,
        },
    });
}

// ---------------------------------------------------------------------------
// Render wrapper factory
// Accepts partial overrides for the user context and router initial entries.
// ---------------------------------------------------------------------------

interface WrapperOptions {
    userContext?: Partial<UserContextType>;
    routerProps?: MemoryRouterProps;
    queryClient?: QueryClient;
}

export function renderWithProviders(
    ui: React.ReactElement,
    {
        userContext = {},
        routerProps = { initialEntries: ["/"] },
        queryClient = makeQueryClient(),
    }: WrapperOptions = {},
    renderOptions?: Omit<RenderOptions, "wrapper">
) {
    const contextValue: UserContextType = {
        ...DEFAULT_USER_CONTEXT,
        ...userContext,
    };

    function Wrapper({ children }: { children: ReactNode }) {
        return (
            <MemoryRouter {...routerProps}>
                <QueryClientProvider client={queryClient}>
                    <UserContext.Provider value={contextValue}>
                        {children}
                    </UserContext.Provider>
                </QueryClientProvider>
            </MemoryRouter>
        );
    }

    return render(ui, { wrapper: Wrapper, ...renderOptions });
}

// ---------------------------------------------------------------------------
// Common fetch mock helpers
// ---------------------------------------------------------------------------

/** Replaces global fetch with a mock that resolves to the given payload. */
export function mockFetchSuccess(payload: unknown, status = 200) {
    return vi.spyOn(globalThis, "fetch").mockResolvedValue(
        new Response(JSON.stringify(payload), {
            status,
            headers: { "Content-Type": "application/json" },
        })
    );
}

/** Replaces global fetch with a mock that resolves to a non-OK response. */
export function mockFetchError(
    status: number,
    errorBody: Record<string, unknown> = {}
) {
    return vi.spyOn(globalThis, "fetch").mockResolvedValue(
        new Response(JSON.stringify(errorBody), {
            status,
            headers: { "Content-Type": "application/json" },
        })
    );
}

/** Replaces global fetch with a mock that rejects (network failure). */
export function mockFetchNetworkError(message = "Network error") {
    return vi.spyOn(globalThis, "fetch").mockRejectedValue(new Error(message));
}

/** Stub for window.confirm — returns the given value. */
export function mockConfirm(returnValue: boolean) {
    return vi.spyOn(window, "confirm").mockReturnValue(returnValue);
}

/** Stub for window.alert — no-op. */
export function mockAlert() {
    return vi.spyOn(window, "alert").mockImplementation(() => { });
}