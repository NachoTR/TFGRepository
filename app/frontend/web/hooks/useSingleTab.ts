import { useEffect, useState } from "react";

export const useSingleTab = () => {
    const [isBlocked, setIsBlocked] = useState(false);

    useEffect(() => {
        const TAB_KEY = "activeTab";
        const TAB_TIMESTAMP_KEY = "activeTabTimestamp"; // for detecting stale tabs
        const TIMEOUT_MS = 5000; // 5 second tolerance for cleanup

        const tabId = crypto.randomUUID?.() ?? `${Date.now()}-${Math.random().toString(16).slice(2)}`;

        // Clean up stale tab entries from crashed/closed mobile tabs
        const cleanupStaleTab = () => {
            const timestamp = localStorage.getItem(TAB_TIMESTAMP_KEY);
            if (timestamp) {
                const elapsed = Date.now() - parseInt(timestamp, 10);
                if (elapsed > TIMEOUT_MS) {
                    // Previous tab is stale (likely closed without cleanup)
                    localStorage.removeItem(TAB_KEY);
                    localStorage.removeItem(TAB_TIMESTAMP_KEY);
                }
            }
        };

        const tryBecomeActive = () => {
            // Remove stale entries before checking
            cleanupStaleTab();

            const current = localStorage.getItem(TAB_KEY);

            if (!current) {
                // No active tab → this tab becomes the active one
                localStorage.setItem(TAB_KEY, tabId);
                localStorage.setItem(TAB_TIMESTAMP_KEY, Date.now().toString()); // New: store timestamp
                return true;
            }

            if (current === tabId) {
                // This tab is already the active one
                localStorage.setItem(TAB_TIMESTAMP_KEY, Date.now().toString()); // New: update timestamp
                return true;
            }

            // Another tab is active → block this one
            return false;
        };

        // Heartbeat to prove this tab is still alive
        let heartbeatInterval: NodeJS.Timeout | null = null;

        const startHeartbeat = () => {
            if (heartbeatInterval) clearInterval(heartbeatInterval);
            heartbeatInterval = setInterval(() => {
                const active = localStorage.getItem(TAB_KEY);
                if (active === tabId) {
                    localStorage.setItem(TAB_TIMESTAMP_KEY, Date.now().toString());
                }
            }, 1000); // Update every second
        };

        const stopHeartbeat = () => {
            if (heartbeatInterval) {
                clearInterval(heartbeatInterval);
                heartbeatInterval = null;
            }
        };

        // Attempt to become the active tab on load
        const ok = tryBecomeActive();
        if (!ok) {
            setIsBlocked(true);
        } else {
            startHeartbeat(); // Start heartbeat if this tab is active
        }

        // Listen for changes in localStorage (triggered by other tabs)
        const onStorage = (e: StorageEvent) => {
            if (e.key === TAB_KEY) {
                const active = localStorage.getItem(TAB_KEY);

                if (active === tabId) {
                    // This tab has become the active one
                    setIsBlocked(false);
                    startHeartbeat(); // Restart heartbeat
                } else {
                    // Another tab is now active → block this one
                    setIsBlocked(true);
                    stopHeartbeat(); // Stop heartbeat when blocked
                }
            } else if (e.key === TAB_TIMESTAMP_KEY && !isBlocked) { // Handle timestamp updates
                // If timestamp was updated by another tab, refresh ours
                const active = localStorage.getItem(TAB_KEY);
                if (active === tabId) {
                    localStorage.setItem(TAB_TIMESTAMP_KEY, Date.now().toString());
                }
            }
        };

        window.addEventListener("storage", onStorage);

        // When closing the tab, release control if this tab was the active one
        const onUnload = () => {
            const active = localStorage.getItem(TAB_KEY);
            if (active === tabId) {
                localStorage.removeItem(TAB_KEY);
                localStorage.removeItem(TAB_TIMESTAMP_KEY); // Clean up timestamp too
            }
            stopHeartbeat(); // Clean up interval
        };

        // pagehide is more reliable than beforeunload on mobile devices
        const onPageHide = () => {
            const active = localStorage.getItem(TAB_KEY);
            if (active === tabId) {
                localStorage.removeItem(TAB_KEY);
                localStorage.removeItem(TAB_TIMESTAMP_KEY);
            }
            stopHeartbeat();
        };

        window.addEventListener("beforeunload", onUnload);
        window.addEventListener("pagehide", onPageHide);

        // Handle visibility changes (tab going to background)
        const onVisibilityChange = () => {
            if (document.visibilityState === "hidden") {
                // Don't clean up immediately, but reduce heartbeat activity
                if (heartbeatInterval) {
                    clearInterval(heartbeatInterval);
                    heartbeatInterval = null;
                }
            } else if (document.visibilityState === "visible" && !isBlocked) {
                // When returning to view, ensure we're still the active tab
                const active = localStorage.getItem(TAB_KEY);
                if (active === tabId) {
                    startHeartbeat();
                    localStorage.setItem(TAB_TIMESTAMP_KEY, Date.now().toString());
                } else if (!active) {
                    // If no active tab exists, take control
                    const ok = tryBecomeActive();
                    if (ok) {
                        setIsBlocked(false);
                        startHeartbeat();
                    }
                }
            }
        };

        document.addEventListener("visibilitychange", onVisibilityChange);

        return () => {
            window.removeEventListener("storage", onStorage);
            window.removeEventListener("beforeunload", onUnload);
            window.removeEventListener("pagehide", onPageHide);
            document.removeEventListener("visibilitychange", onVisibilityChange);
            stopHeartbeat();

            // Final cleanup if this component unmounts while being the active tab
            const active = localStorage.getItem(TAB_KEY);
            if (active === tabId) {
                localStorage.removeItem(TAB_KEY);
                localStorage.removeItem(TAB_TIMESTAMP_KEY);
            }
        };
    }, []);

    return isBlocked;
};