import { describe, it, expect, vi, beforeEach, afterEach } from "vitest";
import { fetchGenres } from "./musicalGenres";

// ---------------------------------------------------------------------------
// musicalGenres.ts
// ---------------------------------------------------------------------------

describe("fetchGenres", () => {
    beforeEach(() => vi.spyOn(globalThis, "fetch"));
    afterEach(() => vi.restoreAllMocks());

    it("GETs /musical-genres", async () => {
        vi.mocked(fetch).mockResolvedValue(
            new Response(JSON.stringify({ musicalGenres: [] }), {
                status: 200,
                headers: { "Content-Type": "application/json" },
            })
        );

        await fetchGenres();

        const [url] = vi.mocked(fetch).mock.calls[0];
        expect(url).toContain("/musical-genres");
    });

    it("returns the genres list", async () => {
        vi.mocked(fetch).mockResolvedValue(
            new Response(JSON.stringify({ musicalGenres: ["Rock", "Pop", "Jazz"] }), {
                status: 200,
                headers: { "Content-Type": "application/json" },
            })
        );

        const result = await fetchGenres();

        expect(result.musicalGenres).toEqual(["Rock", "Pop", "Jazz"]);
    });
});