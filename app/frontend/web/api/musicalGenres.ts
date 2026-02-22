import { API_BASE } from "./apiBase.ts";

export async function fetchGenres() {
    const response = await fetch(`${API_BASE}/musical-genres`);
    if (!response.ok) throw new Error("Failed to fetch genres");
    return response.json();
}