import { Navigate } from "react-router-dom";
import { useUser } from "../context/user/useUser";

interface Props {
    children: JSX.Element;
}

export default function ProtectedRoute({ children }: Props) {
    const { userId, isValidatingUser } = useUser();

    if (isValidatingUser) {
        return null; // or loader
    }

    if (!userId) {
        return <Navigate to="/" replace />;
    }

    return children;
}