import { ReactNode } from "react";
import LanguageSelector from "./LanguageSelector";
import { translations } from "../../utils/i18n";
import DeleteUserButton from "./DeleteUserButton";
import { useUser } from "../../context/user/useUser";

export default function TopBar() {

    const { userId } = useUser();

    return (
        <div
            style={{
                position: "sticky",
                top: 0,
                zIndex: 50,
                width: "100vw",
                marginLeft: "calc(-50vw + 50%)",
                backgroundColor: "#dbeafe",
                borderBottom: "1px solid #ccc",
                boxShadow: "0 1px 3px rgba(0,0,0,0.1)",
            }}
        >
            <div
                style={{
                    maxWidth: "1200px",
                    margin: "0 auto",
                    position: "relative",
                    padding: "12px 24px",
                    display: "flex",
                    alignItems: "center"
                }}
            >
                {/* Left */ }
                <div style={{ display: "flex", alignItems: "center", gap: "8px", flexWrap: "wrap"}}>
                    <LanguageSelector />
                </div>

                {/* Right */}
                {userId && (
                    <div
                        style={{
                            position: "absolute",
                            right: 24,
                            top: "50%",
                            transform: "translateY(-50%)",
                        }}
                    >
                        <DeleteUserButton />
                    </div>
                )}
            </div>
        </div>
    );
}