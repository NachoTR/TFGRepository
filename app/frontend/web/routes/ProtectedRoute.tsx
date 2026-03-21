import { Navigate } from "react-router-dom";
import { useUser } from "../context/user/useUser";
import { ROUTES } from "./routes";

interface Props {
    children: JSX.Element;
}

export default function ProtectedRoute({ children }: Props) {
    const { userId, isValidatingUser } = useUser();

    if (isValidatingUser) {
        return null; // or loader
    }

    if (!userId) {
        return <Navigate to={ ROUTES.CREATE_ACCOUNT} replace />;
    }

    return children;
}