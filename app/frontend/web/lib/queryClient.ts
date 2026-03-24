import { QueryClient } from "@tanstack/react-query";
import { triggerGlobalError } from "../utils/errorBridge";

export const queryClient = new QueryClient({
    defaultOptions: {
        queries: {
            retry: false,
            refetchOnWindowFocus: false,
            refetchOnReconnect: false,
            throwOnError: (error) => {
                triggerGlobalError(error);
                return false;
            },
        },
        mutations: {
            onError: (error) => {
                triggerGlobalError(error);
            },
        },
    },
});