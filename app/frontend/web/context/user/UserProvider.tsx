import * as React from "react"; 
import { useState, useEffect, type ReactNode } from "react";
import { UserContext } from "./UserContext";

interface UserProviderProps {
    children: ReactNode;
}

export function UserProvider({ children }: UserProviderProps) {
    const [userId, setUserId] = useState<string | null>(() =>
        localStorage.getItem("userId")
    );

    const [preferredLanguage, setPreferredLanguage] = useState<string>(() =>
        localStorage.getItem("preferredLanguage") ?? "es"
    );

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