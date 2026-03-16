import { ReactNode } from "react";
import LanguageSelector from "./LanguageSelector";
import { translations } from "../../utils/i18n";
import DeleteUserButton from "./DeleteUserButton";

type TopBarProps = {
    rightContent?: ReactNode;
};

export default function TopBar() {
    return (
        <div 

            style={{
                position: "sticky",
                top: 0,
                zIndex: 50,
                width: "100%",
                display: "flex",
                justifyContent: "space-between",
                alignItems: "center",
                padding: "12px 24px",
                backgroundColor: "#dbeafe", // light blue
                borderBottom: "1px solid #ccc",
                boxShadow: "0 1px 3px rgba(0,0,0,0.1)"
            }}
        
        >

            {/* left */}
            <div

                style={{
                    display: "flex",
                    alignItems: "center",
                    gap: "8px"
                }}

            >
               <LanguageSelector />
            </div>

            {/* right */}
            <div

                style={{
                    display: "flex",
                    gap: "16px"
                }}

            >
                <DeleteUserButton />
            </div>

        </div>
    );
}