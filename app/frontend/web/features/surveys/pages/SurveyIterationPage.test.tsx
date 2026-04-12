import { describe, it, expect, vi, beforeEach, afterEach } from "vitest";
import { screen, fireEvent, waitFor, act } from "@testing-library/react";
import React from "react";
import { renderWithProviders, mockConfirm } from "../../../testInfrastructure";
import SurveyIterationPage from "./SurveyIterationPage";

// ---------------------------------------------------------------------------
// react-router-dom mock
// ---------------------------------------------------------------------------
const mockNavigate = vi.fn();

vi.mock("react-router-dom", async (importOriginal) => {
    const actual = await importOriginal<typeof import("react-router-dom")>();
    return {
        ...actual,
        useNavigate: () => mockNavigate,
        useParams: () => ({ surveyId: "3" }),
    };
});

// ---------------------------------------------------------------------------
// surveys API mock
// ---------------------------------------------------------------------------
const mockRecordChoice = vi.fn();
const mockGoBack = vi.fn();
const mockCancelSurveyProgress = vi.fn();

vi.mock("../../../api/surveys", () => ({
    getNextComparison: vi.fn(),
    recordChoice: (...args: any[]) => mockRecordChoice(...args),
    goBack: (...args: any[]) => mockGoBack(...args),
    cancelSurveyProgress: (...args: any[]) => mockCancelSurveyProgress(...args),
    getUserSurveyStatuses: vi.fn().mockResolvedValue({ userSurveyStatuses: [] }),
}));

// ---------------------------------------------------------------------------
// @tanstack/react-query mock
//
// The component uses useQuery with enabled:false and refetch() in a useEffect.
// The full chain:
//   refetch() → query resolves → data changes → useEffect([data]) fires →
//   loadPair() → setLeft/setRight → useEffect([left,right]) fires →
//   leftEl.src = left → leftEl.load() → canplay → onCanPlay() → setLeft done
//
// In jsdom, HTMLMediaElement never fires events, so canplay never triggers.
// Even with readyState=4 the `if (leftEl.readyState >= 2)` branch runs
// onCanPlay synchronously, BUT only if leftEl is already mounted in the DOM
// when src is set. In tests, React may defer the effect.
//
// FIX: Mock useQuery to return the comparison data directly (no refetch needed).
// The component's useEffect([data]) will fire on the first render with data
// already populated, calling loadPair() synchronously in the effect cycle.
// ---------------------------------------------------------------------------
const COMPARISON_PAYLOAD = {
    leftAudioUrl: "http://cdn/left.mp3",
    rightAudioUrl: "http://cdn/right.mp3",
    currentIteration: 1,
    hasNext: true,
    nextLeftUrl: "http://cdn/next-left.mp3",
    nextRightUrl: "http://cdn/next-right.mp3",
};

// Controls what useQuery returns. Updated per-test via setQueryData().
let _queryData: any = null;
let _queryLoading = false;
const _mockRefetch = vi.fn();

function setQueryData(data: any) {
    _queryData = data;
    _queryLoading = false;
}

vi.mock("@tanstack/react-query", async (importOriginal) => {
    const actual = await importOriginal<typeof import("@tanstack/react-query")>();
    return {
        ...actual,
        useQuery: (options: any) => {
            if (
                Array.isArray(options?.queryKey) &&
                options.queryKey[0] === "comparison"
            ) {
                return {
                    data: _queryData,
                    isLoading: _queryLoading,
                    refetch: _mockRefetch,
                };
            }
            return actual.useQuery(options);
        },
    };
});

// ---------------------------------------------------------------------------
// HTMLMediaElement stub
// readyState = 4 so `if (leftEl.readyState >= 2)` fires onCanPlay synchronously
// ---------------------------------------------------------------------------
function stubMediaElement() {
    Object.defineProperty(window.HTMLMediaElement.prototype, "play", {
        configurable: true, writable: true,
        value: vi.fn().mockResolvedValue(undefined),
    });
    Object.defineProperty(window.HTMLMediaElement.prototype, "pause", {
        configurable: true, writable: true,
        value: vi.fn(),
    });
    Object.defineProperty(window.HTMLMediaElement.prototype, "load", {
        configurable: true, writable: true,
        value: vi.fn(),
    });
    Object.defineProperty(window.HTMLMediaElement.prototype, "readyState", {
        configurable: true,
        get: () => 4,
    });
    Object.defineProperty(window.HTMLMediaElement.prototype, "currentTime", {
        configurable: true, writable: true,
        value: 0,
    });
}

// ---------------------------------------------------------------------------
// Helper: render and wait for the comparison UI to appear
// ---------------------------------------------------------------------------
async function renderAndWait() {
    setQueryData(COMPARISON_PAYLOAD);

    await act(async () => {
        renderWithProviders(<SurveyIterationPage />);
    });

    await waitFor(
        () => expect(screen.getAllByRole("radio")).toHaveLength(2),
        { timeout: 5000 }
    );
}

// ---------------------------------------------------------------------------
// Tests
// ---------------------------------------------------------------------------
describe("SurveyIterationPage", () => {
    beforeEach(() => {
        stubMediaElement();
        mockNavigate.mockReset();
        _mockRefetch.mockReset();
        _queryData = null;
        _queryLoading = false;
        mockRecordChoice.mockResolvedValue(false);
        mockGoBack.mockResolvedValue(undefined);
        mockCancelSurveyProgress.mockResolvedValue(undefined);
        vi.spyOn(window, "alert").mockImplementation(() => { });
    });

    afterEach(() => vi.clearAllMocks());

    // -----------------------------------------------------------------------
    // Loading state
    // -----------------------------------------------------------------------
    it("renders a loading indicator while the first comparison loads", () => {
        _queryData = null;
        _queryLoading = true;
        renderWithProviders(<SurveyIterationPage />);
        expect(screen.getByText(/cargando|loading/i)).toBeInTheDocument();
    });

    // -----------------------------------------------------------------------
    // Success path
    // -----------------------------------------------------------------------
    it("renders two radio buttons once the comparison loads", async () => {
        await renderAndWait();
        expect(screen.getAllByRole("radio")).toHaveLength(2);
    });

    it("shows the current iteration number", async () => {
        await renderAndWait();
        expect(screen.getByText(/1/)).toBeInTheDocument();
    });

    it("no radio is selected on initial load", async () => {
        await renderAndWait();
        const radios = screen.getAllByRole("radio") as HTMLInputElement[];
        expect(radios.every((r) => !r.checked)).toBe(true);
    });

    // -----------------------------------------------------------------------
    // Audio selection
    // -----------------------------------------------------------------------
    it("selects the left radio when clicked", async () => {
        await renderAndWait();
        const [leftRadio] = screen.getAllByRole("radio") as HTMLInputElement[];
        fireEvent.click(leftRadio);
        expect(leftRadio.checked).toBe(true);
    });

    it("selects the right radio when clicked", async () => {
        await renderAndWait();
        const [, rightRadio] = screen.getAllByRole("radio") as HTMLInputElement[];
        fireEvent.click(rightRadio);
        expect(rightRadio.checked).toBe(true);
    });

    it("switches selection from left to right", async () => {
        await renderAndWait();
        const [leftRadio, rightRadio] = screen.getAllByRole("radio") as HTMLInputElement[];
        fireEvent.click(leftRadio);
        fireEvent.click(rightRadio);
        expect(rightRadio.checked).toBe(true);
        expect(leftRadio.checked).toBe(false);
    });

    // -----------------------------------------------------------------------
    // Next button
    // -----------------------------------------------------------------------
    it("Next button is disabled when no audio is selected", async () => {
        await renderAndWait();
        expect(screen.getByRole("button", { name: /siguiente|next/i })).toBeDisabled();
    });

    it("Next button becomes enabled after selecting an audio", async () => {
        await renderAndWait();
        fireEvent.click(screen.getAllByRole("radio")[0]);
        expect(screen.getByRole("button", { name: /siguiente|next/i })).not.toBeDisabled();
    });

    it("calls recordChoice with preferRight=false when left is selected", async () => {
        await renderAndWait();
        fireEvent.click(screen.getAllByRole("radio")[0]);
        fireEvent.click(screen.getByRole("button", { name: /siguiente|next/i }));
        await waitFor(() =>
            expect(mockRecordChoice).toHaveBeenCalledWith(
                expect.any(Number), expect.any(String), { preferRight: false }
            )
        );
    });

    it("calls recordChoice with preferRight=true when right is selected", async () => {
        await renderAndWait();
        fireEvent.click(screen.getAllByRole("radio")[1]);
        fireEvent.click(screen.getByRole("button", { name: /siguiente|next/i }));
        await waitFor(() =>
            expect(mockRecordChoice).toHaveBeenCalledWith(
                expect.any(Number), expect.any(String), { preferRight: true }
            )
        );
    });

    it("navigates to main menu when recordChoice returns true", async () => {
        mockRecordChoice.mockResolvedValue(true);
        await renderAndWait();
        fireEvent.click(screen.getAllByRole("radio")[0]);
        fireEvent.click(screen.getByRole("button", { name: /siguiente|next/i }));
        await waitFor(() => expect(mockNavigate).toHaveBeenCalled(), { timeout: 5000 });
    });

    it("does NOT navigate when recordChoice returns false", async () => {
        mockRecordChoice.mockResolvedValue(false);

        // After recordChoice the component calls refetch(). Simulate the new
        // data arriving by making _mockRefetch update _queryData and trigger
        // a re-render via setQueryData.
        _mockRefetch.mockImplementation(async () => {
            setQueryData({ ...COMPARISON_PAYLOAD, currentIteration: 2 });
        });

        await renderAndWait();
        fireEvent.click(screen.getAllByRole("radio")[0]);
        fireEvent.click(screen.getByRole("button", { name: /siguiente|next/i }));
        await waitFor(() => expect(mockRecordChoice).toHaveBeenCalled());
        expect(mockNavigate).not.toHaveBeenCalled();
    });

    // -----------------------------------------------------------------------
    // GoBack / Stop & Mute / Cancel
    // -----------------------------------------------------------------------
    it("GoBack button is disabled on the first iteration", async () => {
        await renderAndWait();
        expect(screen.getByRole("button", { name: /anterior|previous|atrás|back/i })).toBeDisabled();
    });

    it("Stop & Mute button is disabled when no audio is selected", async () => {
        await renderAndWait();
        expect(screen.getByRole("button", { name: /silenciar|mute|detener|stop/i })).toBeDisabled();
    });

    it("deselects audio when Stop & Mute is clicked", async () => {
        await renderAndWait();
        fireEvent.click(screen.getAllByRole("radio")[0]);
        fireEvent.click(screen.getByRole("button", { name: /silenciar|mute|detener|stop/i }));
        const radios = screen.getAllByRole("radio") as HTMLInputElement[];
        expect(radios.every((r) => !r.checked)).toBe(true);
    });

    it("does not cancel when user dismisses the confirmation dialog", async () => {
        mockConfirm(false);
        await renderAndWait();
        fireEvent.click(screen.getByRole("button", { name: /cancelar|cancel/i }));
        expect(mockNavigate).not.toHaveBeenCalled();
    });

    it("calls cancelSurveyProgress and navigates when user confirms cancel", async () => {
        mockConfirm(true);
        await renderAndWait();
        fireEvent.click(screen.getByRole("button", { name: /cancelar|cancel/i }));
        await waitFor(() => expect(mockNavigate).toHaveBeenCalled(), { timeout: 5000 });
        expect(mockCancelSurveyProgress).toHaveBeenCalled();
    });

    // -----------------------------------------------------------------------
    // Auto-select left after navigating forward
    // -----------------------------------------------------------------------
    it("auto-selects left radio after recording a choice and loading the next pair", async () => {
        mockRecordChoice.mockResolvedValue(false);

        _mockRefetch.mockImplementation(async () => {
            setQueryData({ ...COMPARISON_PAYLOAD, currentIteration: 2 });
        });

        await renderAndWait();
        fireEvent.click(screen.getAllByRole("radio")[1]); // select right
        fireEvent.click(screen.getByRole("button", { name: /siguiente|next/i }));

        await waitFor(() => {
            const radios = screen.getAllByRole("radio") as HTMLInputElement[];
            expect(radios[0].checked).toBe(true);
        }, { timeout: 8000 });
    });
});