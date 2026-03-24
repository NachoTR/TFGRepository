import { useEffect } from "react";
import { setGlobalErrorHandler } from "./utils/errorBridge";
import { useErrorHandler } from "./hooks/useErrorHandler";

export function ErrorHandlerProvider({ children }) {
    const { handle } = useErrorHandler();

    useEffect(() => {
        setGlobalErrorHandler(handle);
    }, [handle]);

    return children;
}