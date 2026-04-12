import { useEffect } from "react";
import { setGlobalErrorHandler } from "./utils/errorBridge";
import { setApiErrorHandler } from "./api/apiClient";
import { useErrorHandler } from "./hooks/useErrorHandler";

export function ErrorHandlerProvider({ children }) {
    const { handle } = useErrorHandler();

    useEffect(() => {
        setGlobalErrorHandler(handle);

        setApiErrorHandler(handle);

        return () => {
            setGlobalErrorHandler(null);
        };
    }, [handle]);


    return children;
}