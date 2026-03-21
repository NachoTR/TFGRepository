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
                width: "100vw",
                left: 0,
                right: 0,
                display: "flex",
                justifyContent: "space-between",
                alignItems: "center",
                padding: "12px 24px",
                backgroundColor: "#dbeafe",
                borderBottom: "1px solid #ccc",
                boxShadow: "0 1px 3px rgba(0,0,0,0.1)",
                marginLeft: "calc(-50vw + 50%)",
                boxSizing: "border-box",
            }}
        >
            <div
                style={{
                    display: "flex",
                    justifyContent: "space-between",
                    alignItems: "center",
                    padding: "12px 24px",
                    maxWidth: "1200px", // o el ancho que prefieras
                    margin: "0 auto",
                    width: "100%",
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
                        alignItems: "center",
                        gap: "16px"
                    }}
                >
                    <DeleteUserButton />
                </div>
            </div>
        </div>
    );
}