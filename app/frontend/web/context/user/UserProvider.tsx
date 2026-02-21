import { useState, useEffect, type ReactNode } from "react";
import { UserContext } from "./UserContext";
import type { Language } from "../../utils/i18n";

interface UserProviderProps {
    children: ReactNode;
}

export function UserProvider({ children }: UserProviderProps) {
    const [userId, setUserId] = useState<string | null>(() =>
        localStorage.getItem("userId")
    );

    const [preferredLanguage, setPreferredLanguage] = useState<Language>(() => { 
        const stored = localStorage.getItem("preferredLanguage");
        return stored === "en" ? "en" : "es";
    });

    useEffect(() => {
        if (userId) {
            localStorage.setItem("userId", userId);
        } else {
            localStorage.removeItem("userId");
        }
    }, [userId]);

    useEffect(() => {
        localStorage.setItem("preferredLanguage", preferredLanguage);
    }, [preferredLanguage]);

    return (
        <UserContext.Provider
            value={{ userId, setUserId, preferredLanguage, setPreferredLanguage }}
        >
            {children}
        </UserContext.Provider>
    );
}