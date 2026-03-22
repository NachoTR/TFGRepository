import { deleteUser } from "../../api/users";
import { useUser } from "../../context/user/useUser";
import { translations } from "../../utils/i18n";
import { useNavigate } from "react-router-dom";
import { ROUTES } from "../../routes/routes"; 

export default function DeleteUserButton() {
    const { userId, setUserId, preferredLanguage } = useUser();
    const navigate = useNavigate();

    const t = translations[preferredLanguage];

    const handleDelete = async () => {
        if (!userId) return;

        const confirmed = window.confirm(t.deleteWarning);
        if (!confirmed) return;

        await deleteUser(userId);

        localStorage.removeItem("userId");
        localStorage.removeItem("preferredLanguage");

        setUserId(null);

        navigate(ROUTES.CREATE_ACCOUNT);
    };

    return (
        <button
            type="button"
            onClick={handleDelete}
            className="redbtn"
        >
            {t.deleteButton}
        </button>
    );
}