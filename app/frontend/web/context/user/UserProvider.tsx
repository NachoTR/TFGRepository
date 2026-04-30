import { useState, useEffect, type ReactNode } from "react";
import { UserContext } from "./UserContext";
import type { Language } from "../../utils/i18n";
import { getUserById, updateUser} from "../../api/users";
import { useQuery, useMutation } from "@tanstack/react-query";

interface UserProviderProps {
    children: ReactNode;
}

export function UserProvider({ children }: UserProviderProps) {
    const [userId, setUserId] = useState<string | null>(() =>
        localStorage.getItem("userId")
    );

    const [preferredLanguage, setPreferredLanguage] = useState<Language>(() => { 
        const stored = localStorage.getItem("preferredLanguage");
        return stored === "en" || stored === "es" || stored === "va"
            ? stored
            : "es";
    });

    // User validation 
    const { isLoading: isValidatingUser, data: validatedUser } = useQuery({
        queryKey: ["validateUser", userId],
        queryFn: () => getUserById(userId!),
        enabled: !!userId,
        retry: false,
    });

    useEffect(() => {
        if (!isValidatingUser && userId && validatedUser === null) {
            setUserId(null);
        }
    }, [isValidatingUser, validatedUser, userId]);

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

    const updateUserMutation = useMutation({
        mutationFn: (lang: Language) =>
            updateUser(userId!, { preferredLanguage: lang }),
        retry: false,
       
    });


    useEffect(() => {
        async function syncLanguage() {
            if (!userId) return;

            updateUserMutation.mutate(preferredLanguage);
           
        }

        syncLanguage();
    }, [preferredLanguage, userId]);

    return (
        <UserContext.Provider
            value={{ userId, setUserId, preferredLanguage, setPreferredLanguage, isValidatingUser }}
        >
            {children}
        </UserContext.Provider>
    );
}