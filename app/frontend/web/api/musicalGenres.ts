import { apiFetch } from "./apiClient";

 export function fetchGenres() {
    return apiFetch<{ musicalGenres: string[] }>(
        "/musical-genres"
    );
}