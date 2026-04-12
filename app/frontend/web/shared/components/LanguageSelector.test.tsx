import { describe, it, expect, vi, afterEach } from "vitest";
import { screen, fireEvent } from "@testing-library/react";
import React from "react";
import { renderWithProviders } from "../../testInfrastructure";
import LanguageSelector from "./LanguageSelector";

describe("LanguageSelector", () => {
    afterEach(() => vi.restoreAllMocks());

    it("shows the current language as selected", () => {
        renderWithProviders(<LanguageSelector />, {
            userContext: { preferredLanguage: "en" },
        });

        const select = screen.getByRole("combobox") as HTMLSelectElement;
        expect(select.value).toBe("en");
    });

    it("calls setPreferredLanguage when the user changes language", () => {
        const setPreferredLanguage = vi.fn();

        renderWithProviders(<LanguageSelector />, {
            userContext: { preferredLanguage: "es", setPreferredLanguage },
        });

        fireEvent.change(screen.getByRole("combobox"), { target: { value: "en" } });

        expect(setPreferredLanguage).toHaveBeenCalledWith("en");
    });

    it("renders both Español and English options", () => {
        renderWithProviders(<LanguageSelector />);

        expect(screen.getByRole("option", { name: "Español" })).toBeInTheDocument();
        expect(screen.getByRole("option", { name: "English" })).toBeInTheDocument();
    });
});