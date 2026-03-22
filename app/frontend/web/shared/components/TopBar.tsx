import { ReactNode } from "react";
import LanguageSelector from "./LanguageSelector";
import { translations } from "../../utils/i18n";
import DeleteUserButton from "./DeleteUserButton";
import { useUser } from "../../context/user/useUser";

type TopBarProps = {
    rightContent?: ReactNode;
};

export default function TopBar() {

    const { userId } = useUser();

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
                gridTemplateColumns: "1fr auto 1fr",
                alignItems: "center",
                padding: 0,
                backgroundColor: "#dbeafe",
                borderBottom: "1px solid #ccc",
                boxShadow: "0 1px 3px rgba(0,0,0,0.1)",
                marginLeft: "calc(-50vw + 50%)",
                boxSizing: "border-box",
                marginTop: 0,
            }}
        >
            <div
                style={{
                    display: "flex",
                    justifyContent: "space-between",
                    alignItems: "center",
                    padding: "12px 24px",
                    maxWidth: "1200px",
                    margin: "0 auto",
                    width: "100%",
                    position: "relative"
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
                        position: "absolute",
                        right: 24,
                        top: "50%",
                        transform: "translateY(-50%)",
                        display: "flex",
                        alignItems: "center",
                        gap: "16px",
                    }}
                >
                    {userId && <DeleteUserButton />}
                </div>
            </div>
        </div>
    );
}