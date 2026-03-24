import { QueryClient } from "@tanstack/react-query";
import { triggerGlobalError } from "../utils/errorBridge";

export const queryClient = new QueryClient({
    defaultOptions: {
        queries: {
            retry: false,
            refetchOnWindowFocus: false,
            onError: triggerGlobalError,
        },
        mutations: {
            onError: triggerGlobalError,
        },
    },
});