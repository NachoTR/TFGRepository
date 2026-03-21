import React from 'react';
import AppRouter from './routes/AppRouter';
import { useSingleTab } from "./hooks/useSingleTab";
import { useUser } from "./context/user/useUser";
import { translations } from "./utils/i18n";


const App: React.FC = () => {

    const isBlocked = useSingleTab();
    const { preferredLanguage } = useUser();
    const t = translations[preferredLanguage];

    if (isBlocked) {
        return (
            <div style={{
                position: "fixed",
                top: 0, left: 0, right: 0, bottom: 0,
                display: "flex",
                justifyContent: "center",
                alignItems: "center",
                fontSize: "26px",
                zIndex: 9999,
                background: "white"
            }}>
                {t.anotherTabOpen}
            </div>
        );
    }

    return <AppRouter />;
};

export default App;