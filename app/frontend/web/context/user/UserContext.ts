import { createContext } from "react";
import type { Language } from "../../utils/i18n";

export interface UserContextType {
    userId: string | null;
    setUserId: (id: string | null) => void;
    preferredLanguage: Language;
    setPreferredLanguage: (lang: Language) => void;
    isValidatingUser: boolean;
}

export const UserContext = createContext<UserContextType | undefined>(
    undefined
);