import { useState, useEffect, type ReactNode } from "react";
import { UserContext } from "./UserContext";
import type { Language } from "../../utils/i18n";
import { getUserById } from "../../api/users";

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

    const [isValidatingUser, setIsValidatingUser] = useState<boolean>(true);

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

    useEffect(() => {
        async function validateUser() {
            if (!userId) {
                setIsValidatingUser(false);
                return;
            }

            try {
                const user = await getUserById(userId);

                // 404 (user not found)
                if (!user) {

                    setUserId(null);
                }

            } catch (error) {
                console.error("Validation error:", error);
            } finally {
                setIsValidatingUser(false);
            }
        }
        validateUser();

    }, []);

    useEffect(() => {
        function handleStorageChange(event: StorageEvent) {
            if (event.key === "userId") {
                setUserId(event.newValue);
            }

            if (event.key === "preferredLanguage" && event.newValue) {
                setPreferredLanguage(event.newValue as Language);
            }
        }

        window.addEventListener("storage", handleStorageChange);

        return () => {
            window.removeEventListener("storage", handleStorageChange);
        };
    }, []);

    return (
        <UserContext.Provider
            value={{ userId, setUserId, preferredLanguage, setPreferredLanguage, isValidatingUser }}
        >
            {children}
        </UserContext.Provider>
    );
}