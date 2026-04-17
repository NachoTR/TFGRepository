import React from "react";
import { useUser } from "../../context/user/useUser";
import { translations } from "../../utils/i18n";

const ErrorPage: React.FC = () => {
    const { preferredLanguage } = useUser();
    const t = translations[preferredLanguage];

    return (
        <div style={{ textAlign: "center", marginTop: "50px" }}>
            <h1>500</h1>
            <p style={{ fontSize: "26px" }}>
                {t.serverError}
            </p>
        </div>
    );
};

export default ErrorPage;