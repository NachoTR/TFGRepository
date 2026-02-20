import { API_BASE } from "./apiBase.ts";

export async function createUser(payload: Record<string, unknown>) {
    const response = await fetch(`${API_BASE}/users`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(payload),
    });
    if (!response.ok) {
        const error = await response.json();
        throw new Error(error.description || "Failed to create user");
    }
    return response.json();
}

