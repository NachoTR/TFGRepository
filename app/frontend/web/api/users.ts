import { API_BASE } from "./apiBase";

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

export async function getUserById(id: string) {
    const response = await fetch(`${API_BASE}/users/${id}`);

    if (!response.ok) {
        if (response.status === 404 || response.status === 400) {
            return null;
        }

        
        const error = await response.json();
        throw new Error(error.description || "Failed to fetch user");
    }

    return response.json();
}

export async function updateUser(id: string, payload: Record<string, unknown>) {

    const response = await fetch(`${API_BASE}/users/${id}`, {
        method: "PATCH",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(payload),
    });

    if (!response.ok) {
        const error = await response.json();
        throw new Error(error.description || "Failed to update user");
    }
}
export async function deleteUser(id: string) {
    const response = await fetch(`${API_BASE}/users/${id}`, {
        method: "DELETE",
    });

    if (!response.ok) {
        const error = await response.json();
        throw new Error(error.description || "Failed to delete user");
    }
}


