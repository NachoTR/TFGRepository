import { useState } from "react"; 
import { useUser } from "../../../context/user/useUser";
import { useNavigate } from "react-router-dom";
import { translations } from "../../../utils/i18n";
import { getUserSurveyStatuses } from "../../../api/surveys";
import { useQuery } from "@tanstack/react-query";
import { ROUTES } from "../../../routes/routes";
import { useSurveyLocalization } from "../../../hooks/useSurveyLocalization";

const textStyle: React.CSSProperties = {
    width: "100%",
    whiteSpace: "pre-line",
    hyphens: "auto",
};

export default function MainMenuPage() {
    const { userId, preferredLanguage } = useUser();
    const t = translations[preferredLanguage];
    const navigate = useNavigate();
    const { getLocalizedName } = useSurveyLocalization();

    const { data, isLoading, isError } = useQuery({
        queryKey: ["userSurveyStatuses", userId],
        queryFn: () => getUserSurveyStatuses(userId!),
        enabled: !!userId,
    });

    const surveys = data?.userSurveyStatuses ?? [];

    const [hoveredSurveyId, setHoveredSurveyId] = useState<number | null>(null);
  
    function getStatusColor(status: string) {
        switch (status) {
            case "not-completed": return "red";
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

        navigate(ROUTES.SURVEY_INTRO(survey.surveyId));
       
    }

    if (isLoading) return <div className="container">{t.loading}</div>;
    if (isError)
        return (
            <div className="container">
                <div className="card">{t.errorLoadingSurveys}</div>
            </div>
        );

    const allCompleted = surveys.length > 0 && surveys.every(
        (survey: any) => survey.status === "completed"
    );


    return (
        <div className="container">
            <div className="card">
                <h2 className="title">{t.mainMenuTitle}</h2>
                <h3 style={{ ...textStyle, marginBottom: "16px" }}>{allCompleted
                    ? t.mainMenuAllSurveysCompleted
                    : t.mainMenuSuggestion}</h3>
                <div></div>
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
                                    backgroundColor: isHovered ? "#f1f5f9" : "#f8fafc",
                                    boxShadow: isHovered
                                        ? "0 4px 6px rgba(0, 0, 0, 0.1)"
                                        : "none",
                                    transition: "background-color 0.2s, box-shadow 0.2s",
                                }}
                            >
                                <h3 style={{ marginBottom: "8px", fontWeight: "600" }}>{getLocalizedName(survey)}</h3>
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