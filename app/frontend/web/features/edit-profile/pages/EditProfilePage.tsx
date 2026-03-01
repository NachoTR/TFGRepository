import { useEffect, useState } from "react";
import { getUserById, updateUser, deleteUser } from "../../../api/users";
import { fetchGenres } from "../../../api/musicalGenres";
import { useUser } from "../../../context/user/useUser";
import { translations } from "../../../utils/i18n";
import { useNavigate } from "react-router-dom";
import Button from "../../../shared/components/Button";
import LanguageSelector from "../../../shared/components/LanguageSelector";

type AttendanceValue =
    | "zero"
    | "one_to_two"
    | "three_to_five"
    | "more_than_five";

export default function EditProfilePage() {
    const { userId, setUserId, preferredLanguage } = useUser();
    const t = translations[preferredLanguage];
    const navigate = useNavigate();

    const [genres, setGenres] = useState<string[]>([]);
    const [selectedGenres, setSelectedGenres] = useState<string[]>([]);
    const [attendance, setAttendance] =
        useState<AttendanceValue>("zero");

    useEffect(() => {
        if (!userId) {
            navigate("/");
            return;
        }

        const loadUser = async (id: string) => {
            const user = await getUserById(id);
            if (!user) {
                setUserId(null);
                navigate("/");
                return;
            }

            setAttendance(user.annualConcertAttendance);
            setSelectedGenres(user.musicalGenres);
        };

        fetchGenres()
            .then((data) => setGenres(data.musicalGenres))
            .catch(console.error);

        loadUser(userId);
    }, [userId]);

    const handleUpdate = async (e: React.FormEvent) => {
        e.preventDefault();
        if (!userId) return;

        await updateUser(userId, {
            annualConcertAttendance: attendance,
            musicalGenres: selectedGenres,
        });

        navigate("/account-created");
    };

    const handleDelete = async () => {
        if (!userId) return;

        const confirmed = window.confirm(t.deleteWarning);
        if (!confirmed) return;

        await deleteUser(userId);

        localStorage.removeItem("userId");
        localStorage.removeItem("preferredLanguage");

        setUserId(null);

        navigate("/");
    };

    const attendanceOptions = [
        { value: "zero", label: "0" },
        { value: "one_to_two", label: "1-2" },
        { value: "three_to_five", label: "3-5" },
        { value: "more_than_five", label: "5+" },
    ];

    return (
        <div className="container">
            <div className="card">

                <LanguageSelector />

                <h2 className="text-lg font-semibold mb-4">
                    {t.editTitle}
                </h2>

                <form onSubmit={handleUpdate}>

                    <div className="mb-4">
                        <label className="block mb-2 font-medium">
                            {t.attendanceLabel}
                        </label>

                        {attendanceOptions.map((option) => (
                            <label key={option.value} className="block">
                                <input
                                    type="radio"
                                    value={option.value}
                                    checked={attendance === option.value}
                                    onChange={() =>
                                        setAttendance(option.value as AttendanceValue)
                                    }
                                    className="mr-2"
                                />
                                {option.label}
                            </label>
                        ))}
                    </div>

                    <div className="mb-4">
                        <label className="block mb-2 font-medium">
                            {t.genresLabel}
                        </label>

                        {genres.map((genre) => (
                            <label key={genre} className="block">
                                <input
                                    type="checkbox"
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

                    <div className="flex gap-4 mt-4">
                        <Button type="submit">
                            {t.updateButton}
                        </Button>

                        <button
                            type="button"
                            onClick={handleDelete}
                            style={{ backgroundColor: "#c20e0e", color: "white" }}
                           >
                            {t.deleteButton}
                        </button>
                    </div>
                </form>
            </div>
        </div>
    );
}