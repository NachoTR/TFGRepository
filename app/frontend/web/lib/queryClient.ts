import { QueryClient } from "@tanstack/react-query";
import { handleError } from "../utils/errorHandler";

export const queryClient = new QueryClient({
    defaultOptions: {
        queries: {
            retry: false,
            refetchOnWindowFocus: false,
            onError: handleError,
        },
        mutations: {
            onError: handleError,
        },
    },
});