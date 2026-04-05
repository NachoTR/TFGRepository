import { describe, it, expect, vi, beforeEach, afterEach } from "vitest";
import { createUser, getUserById, updateUser, deleteUser } from "./users";
import { HttpError } from "./apiClient";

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

const USER_ID = "3f2504e0-4f89-41d3-9a0c-0305e82c3301";

describe("users API", () => {
    beforeEach(() => vi.spyOn(globalThis, "fetch"));
    afterEach(() => vi.restoreAllMocks());

    // -- createUser ----------------------------------------------------------

    describe("createUser", () => {
        it("POSTs to /users with the given payload", async () => {
            vi.mocked(fetch).mockResolvedValue(okJson({ userId: USER_ID }));

            await createUser({ preferredLanguage: "es", musicalGenres: ["Rock"] });

            const [url, options] = vi.mocked(fetch).mock.calls[0];
            expect(url).toContain("/users");
            expect(options?.method).toBe("POST");
            const body = JSON.parse(options?.body as string);
            expect(body.preferredLanguage).toBe("es");
            expect(body.musicalGenres).toEqual(["Rock"]);
        });

        it("returns the new userId on success", async () => {
            vi.mocked(fetch).mockResolvedValue(okJson({ userId: USER_ID }));

            const result = await createUser({});

            expect(result.userId).toBe(USER_ID);
        });

        it("throws HttpError on server error", async () => {
            vi.mocked(fetch).mockResolvedValue(errorJson(500));

            await expect(createUser({})).rejects.toBeInstanceOf(HttpError);
        });
    });

    // -- getUserById ---------------------------------------------------------

    describe("getUserById", () => {
        it("GETs /users/:id", async () => {
            vi.mocked(fetch).mockResolvedValue(okJson({ id: USER_ID }));

            await getUserById(USER_ID);

            const [url] = vi.mocked(fetch).mock.calls[0];
            expect(url).toContain(`/users/${USER_ID}`);
        });

        it("returns user data on 200", async () => {
            vi.mocked(fetch).mockResolvedValue(okJson({ id: USER_ID, preferredLanguage: "en" }));

            const result: any = await getUserById(USER_ID);

            expect(result.id).toBe(USER_ID);
        });

        it("returns null on 404 (user does not exist in DB)", async () => {
            vi.mocked(fetch).mockResolvedValue(errorJson(404, { errorCode: "USER_NOT_FOUND" }));

            const result = await getUserById(USER_ID);

            expect(result).toBeNull();
        });

        it("returns null on 400 (invalid id)", async () => {
            vi.mocked(fetch).mockResolvedValue(errorJson(400));

            const result = await getUserById(USER_ID);

            expect(result).toBeNull();
        });

        it("rethrows on unexpected server error (500)", async () => {
            vi.mocked(fetch).mockResolvedValue(errorJson(500));

            await expect(getUserById(USER_ID)).rejects.toBeInstanceOf(HttpError);
        });
    });

    // -- updateUser ----------------------------------------------------------

    describe("updateUser", () => {
        it("sends PATCH to /users/:id", async () => {
            vi.mocked(fetch).mockResolvedValue(new Response(null, { status: 204 }));

            await updateUser(USER_ID, { preferredLanguage: "en" });

            const [url, options] = vi.mocked(fetch).mock.calls[0];
            expect(url).toContain(`/users/${USER_ID}`);
            expect(options?.method).toBe("PATCH");
        });

        it("includes the payload in the request body", async () => {
            vi.mocked(fetch).mockResolvedValue(new Response(null, { status: 204 }));

            await updateUser(USER_ID, { preferredLanguage: "en" });

            const [, options] = vi.mocked(fetch).mock.calls[0];
            expect(JSON.parse(options?.body as string).preferredLanguage).toBe("en");
        });
    });

    // -- deleteUser ----------------------------------------------------------

    describe("deleteUser", () => {
        it("sends DELETE to /users/:id", async () => {
            vi.mocked(fetch).mockResolvedValue(new Response(null, { status: 204 }));

            await deleteUser(USER_ID);

            const [url, options] = vi.mocked(fetch).mock.calls[0];
            expect(url).toContain(`/users/${USER_ID}`);
            expect(options?.method).toBe("DELETE");
        });

        it("throws HttpError on 404", async () => {
            vi.mocked(fetch).mockResolvedValue(errorJson(404));

            await expect(deleteUser(USER_ID)).rejects.toBeInstanceOf(HttpError);
        });
    });
});