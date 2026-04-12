import { describe, it, expect, vi, beforeEach, afterEach } from "vitest";
import { screen, fireEvent, waitFor } from "@testing-library/react";
import React from "react";
import { renderWithProviders, mockConfirm } from "../../../testInfrastructure";
import { mockNavigate } from "../../../routerTest";
import MainMenuPage from "./MainMenuPage";
import "../../../routerTest";

describe("MainMenuPage", () => {
    beforeEach(() => {
        vi.spyOn(globalThis, "fetch");
        mockNavigate.mockReset();
    });

    afterEach(() => vi.restoreAllMocks());

    const surveys = [
        { surveyId: 1, title: "Rock 1", status: "not-completed" },
        { surveyId: 2, title: "Pop 1", status: "in-progress" },
        { surveyId: 3, title: "Jazz 1", status: "completed" },
    ];

    it("renders a card for each survey returned by the API", async () => {
        vi.mocked(fetch).mockResolvedValue(
            new Response(JSON.stringify({ userSurveyStatuses: surveys }), {
                status: 200, headers: { "Content-Type": "application/json" },
            })
        );
        renderWithProviders(<MainMenuPage />);
        await waitFor(() => {
            expect(screen.getByText("Rock 1")).toBeInTheDocument();
            expect(screen.getByText("Pop 1")).toBeInTheDocument();
            expect(screen.getByText("Jazz 1")).toBeInTheDocument();
        });
    });

    it("shows loading state while fetching", () => {
        vi.mocked(fetch).mockReturnValue(new Promise(() => { }));
        renderWithProviders(<MainMenuPage />);
        expect(screen.getByText(/cargando|loading/i)).toBeInTheDocument();
    });

    it("shows error state when fetch fails — loading disappears and no surveys shown", async () => {
        vi.mocked(fetch).mockResolvedValue(new Response(null, { status: 500 }));
        renderWithProviders(<MainMenuPage />);

        // Loading disappears once the query settles
        await waitFor(() =>
            expect(screen.queryByText(/cargando|loading/i)).not.toBeInTheDocument(),
            { timeout: 3000 }
        );

        // No survey titles rendered in error state
        expect(screen.queryByText("Rock 1")).not.toBeInTheDocument();
        expect(screen.queryByText("Pop 1")).not.toBeInTheDocument();
        expect(screen.queryByText("Jazz 1")).not.toBeInTheDocument();
    });

    it("navigates to survey intro when clicking a non-completed survey", async () => {
        vi.mocked(fetch).mockResolvedValue(
            new Response(JSON.stringify({ userSurveyStatuses: surveys }), {
                status: 200, headers: { "Content-Type": "application/json" },
            })
        );
        renderWithProviders(<MainMenuPage />);
        await waitFor(() => screen.getByText("Rock 1"));
        fireEvent.click(screen.getByText("Rock 1").closest("div")!);
        expect(mockNavigate).toHaveBeenCalled();
    });

    it("asks for confirmation before navigating to a completed survey", async () => {
        const confirmSpy = mockConfirm(false);
        vi.mocked(fetch).mockResolvedValue(
            new Response(JSON.stringify({ userSurveyStatuses: surveys }), {
                status: 200, headers: { "Content-Type": "application/json" },
            })
        );
        renderWithProviders(<MainMenuPage />);
        await waitFor(() => screen.getByText("Jazz 1"));
        fireEvent.click(screen.getByText("Jazz 1").closest("div")!);
        expect(confirmSpy).toHaveBeenCalled();
        expect(mockNavigate).not.toHaveBeenCalled();
    });

    it("navigates to completed survey when user confirms", async () => {
        mockConfirm(true);
        vi.mocked(fetch).mockResolvedValue(
            new Response(JSON.stringify({ userSurveyStatuses: surveys }), {
                status: 200, headers: { "Content-Type": "application/json" },
            })
        );
        renderWithProviders(<MainMenuPage />);
        await waitFor(() => screen.getByText("Jazz 1"));
        fireEvent.click(screen.getByText("Jazz 1").closest("div")!);
        expect(mockNavigate).toHaveBeenCalled();
    });
});