import { useEffect,useRef,useState } from "react"; 
import { useUser } from "../../../context/user/useUser";
import { useNavigate } from "react-router-dom";
import { translations } from "../../../utils/i18n";
import { getUserSurveyStatuses } from "../../../api/surveys";
import { useQuery } from "@tanstack/react-query";
import { ROUTES } from "../../../routes/routes";
import { useSurveyLocalization } from "../../../hooks/useSurveyLocalization";
import "../styles/mainMenuStyles.css"; 

const textStyle: React.CSSProperties = {
    width: "100%",
    whiteSpace: "pre-line",
    hyphens: "auto",
    textAlign: "justify",
};

export default function MainMenuPage() {
    const { userId, preferredLanguage } = useUser();
    const t = translations[preferredLanguage];
    const navigate = useNavigate();
    const { getLocalizedName } = useSurveyLocalization();
    const cardRefs = useRef<HTMLDivElement[]>([]);
    const [maxHeight, setMaxHeight] = useState(0);
    const [gridKey, setGridKey] = useState(0);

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

    const updateMaxHeight = () => {
        const validRefs = cardRefs.current.filter(el => el !== null);
        const heights = validRefs.map(el => el?.offsetHeight || 0);
        const max = Math.max(...heights);
        if (max > 0) {
            setMaxHeight(max);
        }
    };

    // Force recalculation when language changes
    useEffect(() => {
        // 1. Change the key to force a complete re-render of the grid
        setGridKey(prev => prev + 1);

        // 2. Clean maxHeight temporarily
        setMaxHeight(0);

        // 3. Multiple attempts to recalculate after DOM updates
        const tryUpdate = (attempt: number) => {
            setTimeout(() => {
                const validRefs = cardRefs.current.filter(el => el !== null);
                const heights = validRefs.map(el => el?.offsetHeight || 0);
                const max = Math.max(...heights);
                if (max > 0) {
                    setMaxHeight(max);
                } else if (attempt < 10) {
                    // Retry 10 times
                    tryUpdate(attempt + 1);
                }
            }, 50 * attempt);
        };

        tryUpdate(1);

    }, [preferredLanguage]);

    // ResizeObserver for future changes in card content
    useEffect(() => {
        if (!cardRefs.current.length) return;

        const resizeObserver = new ResizeObserver(() => {
            updateMaxHeight();
        });

        cardRefs.current.forEach((card) => {
            if (card) resizeObserver.observe(card);
        });

        // Calculate inmediately
        updateMaxHeight();

        return () => {
            resizeObserver.disconnect();
        };
    }, [gridKey, surveys]); 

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
                <h3
                    style={{
                        ...textStyle,
                        marginBottom: "16px",
                        textAlign: allCompleted ? "center" : textStyle.textAlign,
                    }}
                >
                    {allCompleted ? t.mainMenuAllSurveysCompleted : t.mainMenuSuggestion}
                </h3>

                {!allCompleted && (
                    <div key={gridKey} className="surveys-grid">
                        {surveys.map((survey, index) => {
                            const isHovered = hoveredSurveyId === survey.surveyId;
                            return (
                                <div
                                    key={survey.surveyId}
                                    onClick={() => handleClick(survey)}
                                    onMouseEnter={() => setHoveredSurveyId(survey.surveyId)}
                                    onMouseLeave={() => setHoveredSurveyId(null)}
                                    ref={(el) => (cardRefs.current[index] = el!)}
                                    className="survey-card"
                                    style={{
                                        backgroundColor: isHovered ? "#f1f5f9" : "#f8fafc",
                                        boxShadow: isHovered
                                            ? "0 4px 6px rgba(0, 0, 0, 0.1)"
                                            : "none",
                                        height: maxHeight > 0 ? maxHeight : "auto",
                                    }}
                                >
                                    <div className="survey-card-content">
                                        <h3>
                                            {getLocalizedName(survey)}
                                        </h3>
                                    </div>

                                    <div className="survey-card-status">
                                        <span
                                            style={{
                                                wordBreak: "break-word",
                                                overflowWrap: "break-word",
                                                maxWidth: "calc(100% - 20px)",
                                            }}
                                        >
                                            {t.statusLabels[survey.status]}
                                        </span>
                                        <div
                                            style={{
                                                width: "12px",
                                                height: "12px",
                                                borderRadius: "50%",
                                                backgroundColor: getStatusColor(survey.status),
                                                flexShrink: 0,
                                            }}
                                        />
                                    </div>
                                </div>
                            );
                        })}
                    </div>
                )}
            </div>
        </div>
    );
}