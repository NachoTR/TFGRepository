import { describe, it, expect, vi, beforeEach, afterEach } from "vitest";
import { getNextComparison, recordChoice, goBack, cancelSurveyProgress, getUserSurveyStatuses} from "./surveys";
import { HttpError } from "./apiClient";

// ---------------------------------------------------------------------------
// Helper
// ---------------------------------------------------------------------------

function okJson(body: unknown, status = 200) {
    return new Response(JSON.stringify(body), {
        status,
        headers: { "Content-Type": "application/json" },
    });
}

function errorJson(status: number, body = {}) {
    return new Response(JSON.stringify(body), {
        status,
        headers: { "Content-Type": "application/json" },
    });
}

const SURVEY_ID = 7;
const USER_ID = "3f2504e0-4f89-41d3-9a0c-0305e82c3301";

// ---------------------------------------------------------------------------
// surveys.ts
// ---------------------------------------------------------------------------

describe("surveys API", () => {
    beforeEach(() => vi.spyOn(globalThis, "fetch"));
    afterEach(() => vi.restoreAllMocks());

    // -- getNextComparison ---------------------------------------------------

    describe("getNextComparison", () => {
        it("POSTs to the correct URL with userId in body", async () => {
            vi.mocked(fetch).mockResolvedValue(okJson({ leftAudioUrl: "a.mp3" }));

            await getNextComparison(SURVEY_ID, USER_ID);

            const [url, options] = vi.mocked(fetch).mock.calls[0];
            expect(url).toContain(`/surveys/${SURVEY_ID}/next-comparison`);
            expect(options?.method).toBe("POST");
            expect(JSON.parse(options?.body as string)).toMatchObject({ userId: USER_ID });
        });

        it("returns the comparison payload on success", async () => {
            const payload = { leftAudioUrl: "left.mp3", rightAudioUrl: "right.mp3", currentIteration: 1 };
            vi.mocked(fetch).mockResolvedValue(okJson(payload));

            const result = await getNextComparison(SURVEY_ID, USER_ID);

            expect(result).toEqual(payload);
        });

        it("throws HttpError on non-OK response", async () => {
            vi.mocked(fetch).mockResolvedValue(errorJson(404, { errorCode: "SURVEY_NOT_FOUND" }));

            await expect(getNextComparison(SURVEY_ID, USER_ID)).rejects.toBeInstanceOf(HttpError);
        });
    });

    // -- recordChoice --------------------------------------------------------

    describe("recordChoice", () => {
        it("POSTs to the correct URL with userId and preferRight", async () => {
            vi.mocked(fetch).mockResolvedValue(okJson(false));

            await recordChoice(SURVEY_ID, USER_ID, { preferRight: true });

            const [url, options] = vi.mocked(fetch).mock.calls[0];
            expect(url).toContain(`/surveys/${SURVEY_ID}/record-choice`);
            expect(options?.method).toBe("POST");
            const body = JSON.parse(options?.body as string);
            expect(body.userId).toBe(USER_ID);
            expect(body.preferRight).toBe(true);
        });

        it("returns false when survey is not yet finished", async () => {
            vi.mocked(fetch).mockResolvedValue(okJson(false));

            const result = await recordChoice(SURVEY_ID, USER_ID, { preferRight: false });

            expect(result).toBe(false);
        });

        it("returns true when survey is finished", async () => {
            vi.mocked(fetch).mockResolvedValue(okJson(true));

            const result = await recordChoice(SURVEY_ID, USER_ID, { preferRight: true });

            expect(result).toBe(true);
        });
    });

    // -- goBack --------------------------------------------------------------

    describe("goBack", () => {
        it("POSTs to the correct URL with userId", async () => {
            vi.mocked(fetch).mockResolvedValue(new Response(null, { status: 204 }));

            await goBack(SURVEY_ID, USER_ID);

            const [url, options] = vi.mocked(fetch).mock.calls[0];
            expect(url).toContain(`/surveys/${SURVEY_ID}/go-back`);
            expect(options?.method).toBe("POST");
            expect(JSON.parse(options?.body as string)).toMatchObject({ userId: USER_ID });
        });
    });

    // -- cancelSurveyProgress ------------------------------------------------

    describe("cancelSurveyProgress", () => {
        it("sends DELETE to the correct URL", async () => {
            vi.mocked(fetch).mockResolvedValue(new Response(null, { status: 204 }));

            await cancelSurveyProgress(SURVEY_ID, USER_ID);

            const [url, options] = vi.mocked(fetch).mock.calls[0];
            expect(url).toContain(`/surveys/${SURVEY_ID}/progress`);
            expect(options?.method).toBe("DELETE");
        });

        it("includes userId in body", async () => {
            vi.mocked(fetch).mockResolvedValue(new Response(null, { status: 204 }));

            await cancelSurveyProgress(SURVEY_ID, USER_ID);

            const [, options] = vi.mocked(fetch).mock.calls[0];
            expect(JSON.parse(options?.body as string)).toMatchObject({ userId: USER_ID });
        });
    });

    // -- getUserSurveyStatuses -----------------------------------------------

    describe("getUserSurveyStatuses", () => {
        it("GETs from the correct URL", async () => {
            vi.mocked(fetch).mockResolvedValue(okJson({ userSurveyStatuses: [] }));

            await getUserSurveyStatuses(USER_ID);

            const [url] = vi.mocked(fetch).mock.calls[0];
            expect(url).toContain(`/surveys/get-user-survey-statuses/${USER_ID}`);
        });

        it("returns survey statuses array", async () => {
            const payload = { userSurveyStatuses: [{ surveyId: 1, status: "completed", title: "Song A" }] };
            vi.mocked(fetch).mockResolvedValue(okJson(payload));

            const result: any = await getUserSurveyStatuses(USER_ID);

            expect(result.userSurveyStatuses).toHaveLength(1);
            expect(result.userSurveyStatuses[0].status).toBe("completed");
        });
    });
});
