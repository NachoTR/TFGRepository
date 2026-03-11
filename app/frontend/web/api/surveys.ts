import { API_BASE } from "./apiBase";

export async function getSurveyIntro(surveyId: number) {

    const response = await fetch(
        `${API_BASE}/surveys/${surveyId}/intro`
    );

    if (!response.ok) {
        const error = await response.json();
        throw new Error(error.description || "Failed to fetch survey intro");
    }

    return response.json();
}

export async function getNextComparison(surveyId: number, userId: string) {

    const response = await fetch(`${API_BASE}/surveys/${surveyId}/next-comparison`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ userId })
    });

    if (!response.ok) {
        const error = await response.json();
        throw new Error(error.description || "Failed to get next comparison");
    }

    return response.json();
}

export async function recordChoice(surveyId: number, userId: string, payload: {
    leftAudioId: number;
    rightAudioId: number;
    preferRight: boolean;
}) {

    const response = await fetch(`${API_BASE}/surveys/${surveyId}/record-choice`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ userId, ...payload })
    });

    if (!response.ok) {
        const error = await response.json();
        throw new Error(error.description ||"Failed to record choice");
    }

    return response.json();
}

export async function goBack(surveyId: number, userId: string) {

    const response = await fetch(`${API_BASE}/surveys/${surveyId}/go-back`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ userId })
    });

    if (!response.ok) {
        const error = await response.json();
        throw new Error(error.description || "Failed to go back");
    }

    return response.json();
}

export async function cancelSurveyProgress(surveyId: number, userId: string) {

    const response = await fetch(`${API_BASE}/surveys/${surveyId}/progress`, {
        method: "DELETE",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ userId })
    });

    if (!response.ok) {
        const error = await response.json();
        throw new Error(error.description || "Failed cancel progress");
    }
}