import { describe, it, expect, vi, beforeEach, afterEach } from "vitest";
import { screen, fireEvent, waitFor } from "@testing-library/react";
import React from "react";
import { renderWithProviders, mockAlert } from "../../../testInfrastructure";
import { mockNavigate } from "../../../routerTest";
import { SurveyIntroPage } from "./SurveyIntroPage";
import "../../../routerTest";

describe("SurveyIntroPage", () => {
    beforeEach(() => {
        vi.spyOn(globalThis, "fetch");
        mockNavigate.mockReset();
        mockAlert();
    });

    afterEach(() => vi.restoreAllMocks());

    const surveys = [{ surveyId: 1, title: "Survey One", status: "not-completed" }];

    it("renders the survey title from the API", async () => {
        vi.mocked(fetch).mockResolvedValue(
            new Response(JSON.stringify({ userSurveyStatuses: surveys }), {
                status: 200,
                headers: { "Content-Type": "application/json" },
            })
        );

        renderWithProviders(<SurveyIntroPage />);

        await waitFor(() => expect(screen.getByText("Survey One")).toBeInTheDocument());
    });

    it("renders a start button", async () => {
        vi.mocked(fetch).mockResolvedValue(
            new Response(JSON.stringify({ userSurveyStatuses: surveys }), {
                status: 200,
                headers: { "Content-Type": "application/json" },
            })
        );

        renderWithProviders(<SurveyIntroPage />);

        // Actual button label from i18n: "Acceder a encuesta"
        await waitFor(() =>
            expect(screen.getByRole("button", { name: /acceder/i })).toBeInTheDocument()
        );
    });

    it("navigates to survey iteration on clicking start", async () => {
        vi.mocked(fetch).mockResolvedValue(
            new Response(JSON.stringify({ userSurveyStatuses: surveys }), {
                status: 200,
                headers: { "Content-Type": "application/json" },
            })
        );

        renderWithProviders(<SurveyIntroPage />);

        await waitFor(() => screen.getByRole("button", { name: /acceder/i }));
        fireEvent.click(screen.getByRole("button", { name: /acceder/i }));

        expect(mockNavigate).toHaveBeenCalled();
    });

    it("shows loading while fetching surveys", () => {
        vi.mocked(fetch).mockReturnValue(new Promise(() => { }));

        renderWithProviders(<SurveyIntroPage />);

        expect(screen.getByText(/cargando|loading/i)).toBeInTheDocument();
    });
});