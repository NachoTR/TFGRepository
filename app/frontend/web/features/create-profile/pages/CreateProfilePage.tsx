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

    const [selectedGenres] = useState<string[]>([]);
    const [consentAccepted, setConsentAccepted] = useState(false);

    const [selectedGenreIds, setSelectedGenreIds] = useState<number[]>([]);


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
        switch (preferredLanguage) {
            case "es": return musicalGenre.nameEs;
            case "en": return musicalGenre.nameEn;
            case "va": return musicalGenre.nameVa;
            default: return musicalGenre.nameEs;
        }
    }

    const handleSubmit = (e: React.FormEvent) => {
        e.preventDefault();

        if (!consentAccepted) {
            alert(t.consentNotAcceptedWarning);
            return;
        }

        mutation.mutate({
            preferredLanguage,
            musicalGenreIds: selectedGenreIds, 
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
                            {genres.map((genre) => (
                                <label
                                    key={genre.musicalGenreId}
                                    style={{ display: "flex", alignItems: "center", gap: "8px", marginBottom: "6px" }}
                                >
                                    <input
                                        type="checkbox"
                                        checked={selectedGenreIds.includes(genre.musicalGenreId)}
                                        onChange={(e) => {
                                            const id = genre.musicalGenreId;
                                            if (e.target.checked)
                                                setSelectedGenreIds([...selectedGenreIds, id]);
                                            else
                                                setSelectedGenreIds(selectedGenreIds.filter((g) => g !== id));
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