import { describe, it, expect, vi, afterEach } from "vitest";
import { screen } from "@testing-library/react";
import React from "react";
import { renderWithProviders } from "../../testInfrastructure";
import TopBar from "./TopBar";

describe("TopBar", () => {
    afterEach(() => vi.restoreAllMocks());

    it("renders LanguageSelector", () => {
        renderWithProviders(<TopBar />, { userContext: { userId: "user-1" } });

        // LanguageSelector renders a <select>
        expect(screen.getByRole("combobox")).toBeInTheDocument();
    });

    it("renders DeleteUserButton when userId is present", () => {
        renderWithProviders(<TopBar />, { userContext: { userId: "user-1" } });

        expect(screen.getByRole("button")).toBeInTheDocument();
    });

    it("does not render DeleteUserButton when userId is null", () => {
        renderWithProviders(<TopBar />, { userContext: { userId: null } });

        expect(screen.queryByRole("button")).not.toBeInTheDocument();
    });
});