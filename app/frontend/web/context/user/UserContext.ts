import { createContext } from "react";

export interface UserContextType {
    userId: string | null;
    setUserId: (id: string | null) => void;
    preferredLanguage: string;
    setPreferredLanguage: (lang: string) => void;
}

export const UserContext = createContext<UserContextType | undefined>(
    undefined
);