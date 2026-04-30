import { useState, useRef, useEffect } from "react";
import { useUser } from "../../context/user/useUser";
import { translations } from "../../utils/i18n";
import { useNavigate } from "react-router-dom";
import { ROUTES } from "../../routes/routes";
import { deleteUser } from "../../api/users";
import "../styles/optionsButtonStyles.css"

export default function OptionsButton() {
    const { userId, setUserId, preferredLanguage } = useUser();
    const navigate = useNavigate();
    const t = translations[preferredLanguage];
    const [isOpen, setIsOpen] = useState(false);
    const dropdownRef = useRef<HTMLDivElement>(null);

    // Close dropdown when clicking outside
    useEffect(() => {
        const handleClickOutside = (event: MouseEvent) => {
            if (dropdownRef.current && !dropdownRef.current.contains(event.target as Node)) {
                setIsOpen(false);
            }
        };

        document.addEventListener("mousedown", handleClickOutside);
        return () => document.removeEventListener("mousedown", handleClickOutside);
    }, []);

    const handleCreateAccount = async () => {
        const confirmed = window.confirm(t.createNewAccountWarning);
        if (!confirmed) return;

        localStorage.removeItem("userId");
        localStorage.removeItem("preferredLanguage");
        setUserId(null);
        navigate(ROUTES.CREATE_ACCOUNT);
        setIsOpen(false);
    };

    const handleDeleteAccount = async () => {
        if (!userId) return;

        const confirmed = window.confirm(t.deleteWarning);
        if (!confirmed) return;

        await deleteUser(userId);
        localStorage.removeItem("userId");
        localStorage.removeItem("preferredLanguage");
        setUserId(null);
        navigate(ROUTES.CREATE_ACCOUNT);
        setIsOpen(false);
    };

    return (
        <div className="dropdown" ref={dropdownRef}>
            <button
                type="button"
                onClick={() => setIsOpen(!isOpen)}
                className="btn dropdown-toggle"
            >
                {t.optionsButton} <span className="arrow">{isOpen ? "▲" : "▼"}</span>
            </button>

            {isOpen && (
                <div className="dropdown-menu">
                    <button
                        onClick={handleCreateAccount}
                        className="dropdown-item"
                    >
                        {t.createNewAccount}
                    </button>
                    <button
                        onClick={handleDeleteAccount}
                        className="dropdown-item delete"
                    >
                        {t.deleteAccount}
                    </button>
                    <button
                        onClick={() => setIsOpen(false)}
                        className="dropdown-item cancel"
                    >
                        Cancelar
                    </button>
                </div>
            )}
        </div>
    );
}