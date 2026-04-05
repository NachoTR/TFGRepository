import { describe, it, expect, vi, beforeEach, afterEach } from "vitest";
import { screen, fireEvent, waitFor } from "@testing-library/react";
import React from "react";
import { renderWithProviders } from "../../testInfrastructure";
import DeleteUserButton from "./DeleteUserButton";

// ---------------------------------------------------------------------------
// Mock react-router-dom DIRECTLY in this file (not via routerTest side-effect).
// vi.mock() must be in the same file as the component under test so Vitest
// can hoist it before any module is evaluated.
// ---------------------------------------------------------------------------
const mockNavigate = vi.fn();

vi.mock("react-router-dom", async (importOriginal) => {
    const actual = await importOriginal<typeof import("react-router-dom")>();
    return {
        ...actual,
        useNavigate: () => mockNavigate,
        useParams: () => ({}),
    };
});

// ---------------------------------------------------------------------------
// Mock the users API
// ---------------------------------------------------------------------------
const mockDeleteUser = vi.fn();

vi.mock("../../api/users", () => ({
    deleteUser: (...args: any[]) => mockDeleteUser(...args),
    getUserById: vi.fn().mockResolvedValue(null),
    updateUser: vi.fn().mockResolvedValue(undefined),
    createUser: vi.fn(),
}));

// ---------------------------------------------------------------------------
// Tests
// ---------------------------------------------------------------------------
describe("DeleteUserButton", () => {
    beforeEach(() => {
        mockDeleteUser.mockResolvedValue(undefined);
        mockNavigate.mockReset();
        localStorage.setItem("userId", "user-1");
        localStorage.setItem("preferredLanguage", "es");
    });

    afterEach(() => vi.clearAllMocks());

    it("does nothing when user cancels the confirmation dialog", async () => {
        vi.spyOn(window, "confirm").mockReturnValue(false);
        renderWithProviders(<DeleteUserButton />, { userContext: { userId: "user-1" } });
        fireEvent.click(screen.getByRole("button"));
        expect(mockDeleteUser).not.toHaveBeenCalled();
        expect(mockNavigate).not.toHaveBeenCalled();
    });

    it("calls deleteUser API, clears localStorage and navigates on confirm", async () => {
        vi.spyOn(window, "confirm").mockReturnValue(true);
        const setUserId = vi.fn();

        renderWithProviders(<DeleteUserButton />, {
            userContext: { userId: "user-1", setUserId },
        });

        fireEvent.click(screen.getByRole("button"));

        await waitFor(() => expect(mockNavigate).toHaveBeenCalled());

        expect(mockDeleteUser).toHaveBeenCalledWith("user-1");
        expect(localStorage.getItem("userId")).toBeNull();
        expect(localStorage.getItem("preferredLanguage")).toBeNull();
        expect(setUserId).toHaveBeenCalledWith(null);
    });

    it("does not call deleteUser when userId is null", () => {
        vi.spyOn(window, "confirm").mockReturnValue(true);
        renderWithProviders(<DeleteUserButton />, { userContext: { userId: null } });
        fireEvent.click(screen.getByRole("button"));
        expect(mockDeleteUser).not.toHaveBeenCalled();
    });
});