import { useEffect, useState } from "react";
import { createUser } from "../../../api/users";
import { useQuery, useMutation } from "@tanstack/react-query";
import { useUser } from "../../../context/user/useUser";
import { translations } from "../../../utils/i18n";
import { useNavigate } from "react-router-dom";
import LanguageSelector from "../../../shared/components/LanguageSelector";
import { ROUTES } from "../../../routes/routes";

const textStyle: React.CSSProperties = {
    width: "100%",
    whiteSpace: "pre-line",
    hyphens: "auto"
};

export default function CreateProfile() {
    const { preferredLanguage, setUserId, userId } = useUser();
    const t = translations[preferredLanguage];
    const navigate = useNavigate();

    const [selectedGenres] = useState<string[]>([]);
    const [consentAccepted, setConsentAccepted] = useState(false);

    const mutation = useMutation({
        mutationFn: createUser,
        onSuccess: (data) => {
            setUserId(data.userId);
            navigate(ROUTES.MAIN_MENU);
        },
    });


    const handleSubmit = (e: React.FormEvent) => {
        e.preventDefault();

        if (!consentAccepted) {
            alert(t.consentNotAcceptedWarning);
            return;
        }

        mutation.mutate({
            preferredLanguage
        });
    };

    return (
        <div className="container">
            <div className="card">

                <form onSubmit={handleSubmit}>
                    <h2
                        className="title"
                        style={{ ...textStyle, marginBottom: "24px" }}
                    >
                        {t.title}
                    </h2>

                    <div style={{ ...textStyle, marginBottom: "16px", textAlign: "justify" }}>
                        {t.consentText}
                    </div>


                    <div style={{ display: "flex", alignItems: "center", gap: "16px", justifyContent: "center" }}>
                        <label style={{ display: "flex", alignItems: "center", gap: "8px", margin: 0 }}>
                            <input
                                type="checkbox"
                                checked={consentAccepted}
                                onChange={(e) => setConsentAccepted(e.target.checked)}
                            />
                            {t.acceptConsent}
                        </label>

                        <button type="submit" className="btn">{t.submit}</button>
                    </div>
                </form>
            </div>
        </div>
    );
}