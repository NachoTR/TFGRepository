import { useUser } from "../../../context/user/useUser";
import { translations } from "../../../utils/i18n";
import LanguageSelector from "../../../shared/components/LanguageSelector";
import { useNavigate } from "react-router-dom";
import Button from "../../../shared/components/Button";


export default function AccountCreatedPage() {
    const { userId, preferredLanguage } = useUser();
    const t = translations[preferredLanguage];
    const navigate = useNavigate();

    return (
        <div className="container">
            <div className="card">

                <LanguageSelector />

                <h1 className="text-xl font-semibold mb-2">
                    {t.accountCreatedTitle}
                </h1>

                <p className="text-slate-600">
                    {t.accountCreatedDescription}
                </p>

                <p className="mt-2 text-sm text-slate-500 break-all">
                    {userId}

                </p>

                <Button onClick={() => navigate("/edit-profile")}>
                    {t.editTitle}
                </Button>
            </div>
        </div>
    );
}