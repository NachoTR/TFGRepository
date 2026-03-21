import { apiFetch, HttpError } from "./apiClient";

export function createUser(payload: Record<string, unknown>) {
    return apiFetch<{ userId: string }>("/users", {
        method: "POST",
        body: JSON.stringify(payload),
    });
}

export async function getUserById(id: string) {
    try {
        return await apiFetch(`/users/${id}`);
    } catch (error) {
        if (error instanceof HttpError) {
            if (error.status === 404 || error.status === 400) {
                return null; // ← business case 
            }
        }
        throw error; // ← remaining errors are unexpected and should be handled by the caller
    }
}

export function updateUser(id: string, payload: Record<string, unknown>) {
    return apiFetch(`/users/${id}`, {
        method: "PATCH",
        body: JSON.stringify(payload),
    });
}

export function deleteUser(id: string) {
    return apiFetch(`/users/${id}`, {
        method: "DELETE",
    });
}


