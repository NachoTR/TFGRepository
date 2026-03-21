import { apiFetch } from "./apiClient";

export function getNextComparison(surveyId: number, userId: string) {
    return apiFetch(`/surveys/${surveyId}/next-comparison`, {
        method: "POST",
        body: JSON.stringify({ userId }),
    });
}

export function recordChoice(
    surveyId: number,
    userId: string,
    payload: { preferRight: boolean }
) {
    return apiFetch<boolean>(`/surveys/${surveyId}/record-choice`, {
        method: "POST",
        body: JSON.stringify({ userId, ...payload }),
    });
}

export function goBack(surveyId: number, userId: string) {
    return apiFetch(`/surveys/${surveyId}/go-back`, {
        method: "POST",
        body: JSON.stringify({ userId }),
    });
}

export function cancelSurveyProgress(surveyId: number, userId: string) {
    return apiFetch(`/surveys/${surveyId}/progress`, {
        method: "DELETE",
        body: JSON.stringify({ userId }),
    });
}

export function getUserSurveyStatuses(userId: string) {
    return apiFetch(`/surveys/get-user-survey-statuses/${userId}`);
}