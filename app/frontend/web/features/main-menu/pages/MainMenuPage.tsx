import { useState } from "react"; // <- importante importarlo
import { useUser } from "../../../context/user/useUser";
import { useNavigate } from "react-router-dom";
import { translations } from "../../../utils/i18n";
import { getUserSurveyStatuses } from "../../../api/surveys";
import { useQuery } from "@tanstack/react-query";

export default function MainMenuPage() {
    const { userId, preferredLanguage } = useUser();
    const t = translations[preferredLanguage];
    const navigate = useNavigate();

    const { data, isLoading, isError } = useQuery({
        queryKey: ["userSurveyStatuses", userId],
        queryFn: () => getUserSurveyStatuses(userId!),
        enabled: !!userId,
    });

    const surveys = data?.userSurveyStatuses ?? [];

    const [hoveredSurveyId, setHoveredSurveyId] = useState<number | null>(null);

    function getStatusColor(status: string) {
        switch (status) {
            case "not-started": return "red";
            case "in-progress": return "yellow";
            case "completed": return "green";
            default: return "gray";
        }
    }

    function handleClick(survey: any) {
        if (survey.status === "completed") {
            const confirmed = window.confirm(t.surveyAlreadyCompletedWarning);
            if (!confirmed) return;
        }
        navigate(`/surveys/${survey.surveyId}`, {
            state: { surveyTitle: survey.title },
        });
    }

    if (isLoading) return <div className="container">{t.loading}</div>;
    if (isError)
        return (
            <div className="container">
                <div className="card">{t.errorLoadingSurveys}</div>
            </div>
        );

    return (
        <div className="container">
            <div className="card">
                <h2 className="text-lg font-semibold mb-4">{t.mainMenuTitle}</h2>
                <div
                    style={{
                        display: "grid",
                        gridTemplateColumns: "repeat(2, 1fr)",
                        gap: "16px",
                    }}
                >
                    {surveys.map((survey: any) => {
                        const isHovered = hoveredSurveyId === survey.surveyId;
                        return (
                            <div
                                key={survey.surveyId}
                                onClick={() => handleClick(survey)}
                                onMouseEnter={() => setHoveredSurveyId(survey.surveyId)}
                                onMouseLeave={() => setHoveredSurveyId(null)}
                                style={{
                                    border: "1px solid #ccc",
                                    borderRadius: "8px",
                                    padding: "16px",
                                    cursor: "pointer",
                                    backgroundColor: isHovered ? "#f1f5f9" : "white",
                                    boxShadow: isHovered
                                        ? "0 4px 6px rgba(0, 0, 0, 0.1)"
                                        : "none",
                                    transition: "background-color 0.2s, box-shadow 0.2s",
                                }}
                            >
                                <h3 style={{ marginBottom: "8px" }}>{survey.title}</h3>
                                <div
                                    style={{
                                        display: "flex",
                                        justifyContent: "space-between",
                                        alignItems: "center",
                                    }}
                                >
                                    <span>{t.statusLabels[survey.status]}</span>
                                    <div
                                        style={{
                                            width: "12px",
                                            height: "12px",
                                            borderRadius: "50%",
                                            backgroundColor: getStatusColor(survey.status),
                                        }}
                                    />
                                </div>
                            </div>
                        );
                    })}
                </div>
            </div>
        </div>
    );
}