import { describe, it, expect, vi, afterEach } from "vitest";
import { screen } from "@testing-library/react";
import React from "react";
import { renderWithProviders } from "../testInfrastructure";
import ProtectedRoute from "./ProtectedRoute";

// routerTest.ts already mocks react-router-dom (useNavigate + useParams).
// Navigate is used as a real component inside MemoryRouter provided by
// renderWithProviders, so the redirect actually works – we just need to
// check the *outcome* (protected content absent / present) rather than
// looking for a stub element.
import "../routerTest";

describe("ProtectedRoute", () => {
    afterEach(() => vi.restoreAllMocks());

    it("renders children when userId is present", () => {
        renderWithProviders(
            <ProtectedRoute>
                <div data-testid="protected-content">Protected</div>
            </ProtectedRoute>,
            { userContext: { userId: "user-1", isValidatingUser: false } }
        );

        expect(screen.getByTestId("protected-content")).toBeInTheDocument();
    });

    it("does not render children when userId is null (redirects to create-account)", () => {
        renderWithProviders(
            <ProtectedRoute>
                <div data-testid="protected-content">Protected</div>
            </ProtectedRoute>,
            { userContext: { userId: null, isValidatingUser: false } }
        );

        // The protected content must NOT be rendered when the user is not logged in.
        expect(screen.queryByTestId("protected-content")).not.toBeInTheDocument();
    });

    it("renders nothing while validating user", () => {
        const { container } = renderWithProviders(
            <ProtectedRoute>
                <div data-testid="content">Content</div>
            </ProtectedRoute>,
            { userContext: { userId: "user-1", isValidatingUser: true } }
        );

        expect(screen.queryByTestId("content")).not.toBeInTheDocument();
        expect(container.firstChild).toBeNull();
    });
});