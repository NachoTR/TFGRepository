import { useEffect, useState } from "react";
import { createUser } from "../../../api/users";
import { fetchGenres } from "../../../api/musicalGenres";
import { useUser } from "../../../context/user/useUser";
import { translations } from "../../../utils/i18n";
import Button from "../../../shared/components/Button";
import { useNavigate } from "react-router-dom";
import LanguageSelector from "../../../shared/components/LanguageSelector";

type AttendanceValue =
    | "zero"
    | "one_to_two"
    | "three_to_five"
    | "more_than_five";

export default function CreateProfile() {
    const { preferredLanguage, setUserId, userId } = useUser();
    const t = translations[preferredLanguage];
    const navigate = useNavigate();

    const [genres, setGenres] = useState<string[]>([]);
    const [selectedGenres, setSelectedGenres] = useState<string[]>([]);
    const [attendance, setAttendance] = useState<string>("zero");
    const [consentAccepted, setConsentAccepted] = useState(false);

    useEffect(() => {
        fetchGenres()
            .then((data) => setGenres(data.musicalGenres))
            .catch(console.error);
    }, []);

    useEffect(() => {
        if (userId) {
            navigate("/account-created");
        }
    }, [userId, navigate]);

    const handleSubmit = async (e: React.FormEvent) => {
        e.preventDefault();

        if (!consentAccepted) {
            alert("You must accept the consent.");
            return;
        }

        const payload = {
            preferredLanguage,
            annualConcertAttendance: attendance,
            musicalGenres: selectedGenres,
        };

        try {
            const response = await createUser(payload);
            setUserId(response.userId);
            navigate("/account-created");
        } catch (error: unknown) {
            if (error instanceof Error) {
                alert(error.message);
            } else {
                alert("Unexpected error");
            }
        }
    };

    const attendanceOptions: {
        value: AttendanceValue;
        label: string;
    }[] = [
            { value: "zero", label: "0" },
            { value: "one_to_two", label: "1-2" },
            { value: "three_to_five", label: "3-5" },
            { value: "more_than_five", label: "5+" },
    ];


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
                            {t.attendanceLabel}
                        </label>

                        {attendanceOptions.map((option) => (
                                <label key={option.value} className="block">
                                    <input
                                        type="radio"
                                        name="attendance"
                                        value={option.value}
                                        checked={attendance === option.value}
                                        onChange={() =>
                                            setAttendance(option.value)
                                        }
                                        className="mr-2"
                                    />
                                    {option.label}
                                </label>
                            )
                        )}
                    </div>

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