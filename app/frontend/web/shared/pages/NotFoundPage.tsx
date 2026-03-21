import React from "react";
import { useUser } from "../../context/user/useUser";
import { translations } from "../../utils/i18n";

const NotFoundPage: React.FC = () => {

    const { preferredLanguage } = useUser();
    const t = translations[preferredLanguage];

    return (
        <div style={{ textAlign: "center", marginTop: "50px" }}>
            <h1>404</h1>
            <p
                style={{
                    fontSize: "26px",
                }}
           >
               {t.pageNotFound}
           </p> 
        </div>
    );
};

export default NotFoundPage;