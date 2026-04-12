// features/create-profile/pages/CreateProfilePage.test.tsx

import { describe, it, expect, vi, beforeEach, afterEach } from "vitest";
import { screen, fireEvent, waitFor } from "@testing-library/react";
import React from "react";
import { renderWithProviders, mockAlert } from "../../../testInfrastructure";
import CreateProfile from "./CreateProfilePage";

// ---------------------------------------------------------------------------
// Mock react-router-dom DIRECTLY in this file.
// A side-effect import of routerTest.ts is NOT enough: vi.mock() must be
// declared in the same file that imports the component under test so that
// Vitest hoists it before the component module is evaluated.
// ---------------------------------------------------------------------------
const mockNavigate = vi.fn();

vi.mock("react-router-dom", async (importOriginal) => {
    const actual = await importOriginal<typeof import("react-router-dom")>();
    return {
        ...actual,
        useNavigate: () => mockNavigate,
        useParams: () => ({ surveyId: "1" }),
    };
});

// ---------------------------------------------------------------------------
// Mock the users API
// ---------------------------------------------------------------------------
const mockCreateUser = vi.fn();

vi.mock("../../../api/users", () => ({
    createUser: (...args: any[]) => mockCreateUser(...args),
    getUserById: vi.fn().mockResolvedValue(null),
    updateUser: vi.fn().mockResolvedValue(undefined),
    deleteUser: vi.fn(),
}));

// ---------------------------------------------------------------------------
// Tests
// ---------------------------------------------------------------------------
describe("CreateProfilePage", () => {
    beforeEach(() => {
        vi.spyOn(globalThis, "fetch");
        mockAlert();
        mockNavigate.mockReset();
        mockCreateUser.mockResolvedValue({ userId: "new-user-id" });
    });

    afterEach(() => vi.restoreAllMocks());

    it("renders the genre checkboxes returned by the API", async () => {
        vi.mocked(fetch).mockResolvedValue(
            new Response(JSON.stringify({ musicalGenres: ["Rock", "Jazz", "Pop"] }), {
                status: 200, headers: { "Content-Type": "application/json" },
            })
        );
        renderWithProviders(<CreateProfile />, { userContext: { userId: null } });
        await waitFor(() => {
            expect(screen.getByText("Rock")).toBeInTheDocument();
            expect(screen.getByText("Jazz")).toBeInTheDocument();
            expect(screen.getByText("Pop")).toBeInTheDocument();
        });
    });

    it("shows a warning alert when submitting without accepting consent", async () => {
        vi.mocked(fetch).mockResolvedValue(
            new Response(JSON.stringify({ musicalGenres: [] }), {
                status: 200, headers: { "Content-Type": "application/json" },
            })
        );
        const alertSpy = vi.spyOn(window, "alert").mockImplementation(() => { });
        renderWithProviders(<CreateProfile />, { userContext: { userId: null } });
        fireEvent.click(screen.getByRole("button", { name: /guardar/i }));
        await waitFor(() => expect(alertSpy).toHaveBeenCalled());
    });

    it("calls createUser API and navigates to main menu on successful submit", async () => {
        const setUserId = vi.fn();
        vi.mocked(fetch).mockResolvedValue(
            new Response(JSON.stringify({ musicalGenres: ["Rock"] }), {
                status: 200, headers: { "Content-Type": "application/json" },
            })
        );
        renderWithProviders(<CreateProfile />, { userContext: { userId: null, setUserId } });

        await waitFor(() => screen.getByText("Rock"));
        fireEvent.click(screen.getByRole("checkbox", { name: /aceptar consentimiento/i }));
        fireEvent.click(screen.getByRole("button", { name: /guardar/i }));

        await waitFor(() => expect(setUserId).toHaveBeenCalledWith("new-user-id"));
        // mockNavigate is now the real mock because vi.mock is declared in this file
        expect(mockNavigate).toHaveBeenCalled();
    });

    it("toggles genre checkboxes correctly", async () => {
        vi.mocked(fetch).mockResolvedValue(
            new Response(JSON.stringify({ musicalGenres: ["Rock"] }), {
                status: 200, headers: { "Content-Type": "application/json" },
            })
        );
        renderWithProviders(<CreateProfile />, { userContext: { userId: null } });
        await waitFor(() => screen.getByText("Rock"));
        const checkbox = screen.getByRole("checkbox", { name: /rock/i });
        expect(checkbox).not.toBeChecked();
        fireEvent.click(checkbox);
        expect(checkbox).toBeChecked();
        fireEvent.click(checkbox);
        expect(checkbox).not.toBeChecked();
    });
});