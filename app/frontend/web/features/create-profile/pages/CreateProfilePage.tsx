import { useEffect, useState } from "react";
import { createUser } from "../../../api/users";
import { useQuery, useMutation } from "@tanstack/react-query";
import { fetchGenres } from "../../../api/musicalGenres";
import { useUser } from "../../../context/user/useUser";
import { translations } from "../../../utils/i18n";
import Button from "../../../shared/components/Button";
import { useNavigate } from "react-router-dom";
import LanguageSelector from "../../../shared/components/LanguageSelector";
import { ROUTES } from "../../../routes/routes";

export default function CreateProfile() {
    const { preferredLanguage, setUserId, userId } = useUser();
    const t = translations[preferredLanguage];
    const navigate = useNavigate();

    const [selectedGenres, setSelectedGenres] = useState<string[]>([]);
    const [consentAccepted, setConsentAccepted] = useState(false);


    const { data } = useQuery({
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

    const handleSubmit = (e: React.FormEvent) => {
        e.preventDefault();

        if (!consentAccepted) {
            alert("You must accept the consent.");
            return;
        }

        mutation.mutate({
            preferredLanguage,
            musicalGenres: selectedGenres,
        });
    };

    return (
        <div className="container">
            <div className="card">

                <LanguageSelector />

                <form onSubmit={handleSubmit}>
                    <h2 className="text-lg font-semibold mb-4">
                        {t.title}
                    </h2>

                    <div className="mb-4">
                        <label className="block mb-2 font-medium">
                            {t.genresLabel}
                        </label>

                        {genres.map((genre) => (
                            <label key={genre} className="block">
                                <input
                                    type="checkbox"
                                    value={genre}
                                    checked={selectedGenres.includes(genre)}
                                    onChange={(e) => {
                                        if (e.target.checked)
                                            setSelectedGenres([
                                                ...selectedGenres,
                                                genre,
                                            ]);
                                        else
                                            setSelectedGenres(
                                                selectedGenres.filter(
                                                    (g) => g !== genre
                                                )
                                            );
                                    }}
                                    className="mr-2"
                                />
                                {genre}
                            </label>
                        ))}
                    </div>

                    <div className="mb-4 max-h-40 overflow-y-scroll border p-2 text-sm whitespace-pre-line">
                        {t.consentText}
                    </div>

                    <label className="block mb-4">
                        <input
                            type="checkbox"
                            checked={consentAccepted}
                            onChange={(e) =>
                                setConsentAccepted(e.target.checked)
                            }
                            className="mr-2"
                        />
                        {t.acceptConsent}
                    </label>

                    <Button type="submit">{t.submit}</Button>
                </form>
            </div>
        </div>
    );
}