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