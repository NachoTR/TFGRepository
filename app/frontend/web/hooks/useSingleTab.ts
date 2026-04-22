import { useEffect, useState } from "react";

export const useSingleTab = () => {
    const [isBlocked, setIsBlocked] = useState(false);

    useEffect(() => {
        const TAB_KEY = "activeTab";
        const tabId = crypto.randomUUID?.() ?? `${Date.now()}-${Math.random().toString(16).slice(2)}`;

        const tryBecomeActive = () => {
            const current = localStorage.getItem(TAB_KEY);

            if (!current) {
                // No active tab → this tab becomes the active one
                localStorage.setItem(TAB_KEY, tabId);
                return true;
            }

            if (current === tabId) {
                // This tab is already the active one
                return true;
            }

            // Another tab is active → block this one
            return false;
        };

        // Attempt to become the active tab on load
        const ok = tryBecomeActive();
        if (!ok) setIsBlocked(true);

        // Listen for changes in localStorage (triggered by other tabs)
        const onStorage = (e: StorageEvent) => {
            if (e.key === TAB_KEY) {
                const active = localStorage.getItem(TAB_KEY);

                if (active === tabId) {
                    // This tab has become the active one
                    setIsBlocked(false);
                } else {
                    // Another tab is now active → block this one
                    setIsBlocked(true);
                }
            }
        };

        window.addEventListener("storage", onStorage);

        // When closing the tab, release control if this tab was the active one
        const onUnload = () => {
            const active = localStorage.getItem(TAB_KEY);
            if (active === tabId) {
                localStorage.removeItem(TAB_KEY);
            }
        };

        window.addEventListener("beforeunload", onUnload);

        return () => {
            window.removeEventListener("storage", onStorage);
            window.removeEventListener("beforeunload", onUnload);
        };
    }, []);

    return isBlocked;
};
