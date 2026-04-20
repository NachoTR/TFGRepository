import { useEffect, useState } from "react";
import { createUser } from "../../../api/users";
import { useQuery, useMutation } from "@tanstack/react-query";
import { fetchGenres } from "../../../api/musicalGenres";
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

    const [selectedGenres, setSelectedGenres] = useState<string[]>([]);
    const [consentAccepted, setConsentAccepted] = useState(false);


    const { data, isLoading, isFetching, isError } = useQuery({
        queryKey: ["genres"],
        queryFn: fetchGenres,
    });

    const genres = data?.musicalGenres ?? [];

    const mutation = useMutation({
        mutationFn: createUser,
        onSuccess: (data) => {
            setUserId(data.userId);
            navigate(ROUTES.MAIN_MENU);
        },
    });

    function getLocalizedName(musicalGenre: any) {
        return preferredLanguage === "es" ? musicalGenre.nameEs : musicalGenre.nameEn;
    }

    const handleSubmit = (e: React.FormEvent) => {
        e.preventDefault();

        if (!consentAccepted) {
            alert(t.consentNotAcceptedWarning);
            return;
        }

        mutation.mutate({
            preferredLanguage,
            musicalGenres: selectedGenres,
        });
    };

    if (isLoading || isFetching) {
        return <div className="container">{t.loading}</div>;
    }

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


                    <div style={{ marginBottom: "32px" }}>

                        <div style={{ marginBottom: "12px" }}>
                            <label className="block font-medium" style={textStyle}>
                                {t.genresLabel}
                            </label>
                        </div>



                        <div style={{ display: "flex", flexWrap: "wrap", gap: "16px", justifyContent: "center" }}>
                            {genres.map((genre,index) => (
                                <label
                                    key={index}
                                    style={{ display: "flex", alignItems: "center", gap: "8px", marginBottom: "6px" }}
                                >
                                    <input
                                        type="checkbox"
                                        value={getLocalizedName(genre)}
                                        checked={selectedGenres.includes(getLocalizedName(genre))}
                                        onChange={(e) => {
                                            if (e.target.checked)
                                                setSelectedGenres([...selectedGenres, getLocalizedName(genre)]);
                                            else
                                                setSelectedGenres(
                                                    selectedGenres.filter((g) => g !== getLocalizedName(genre))
                                                );
                                        }}
                                    />
                                    <span>{getLocalizedName(genre)}</span>
                                </label>
                            ))}
                        </div>
                    </div>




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