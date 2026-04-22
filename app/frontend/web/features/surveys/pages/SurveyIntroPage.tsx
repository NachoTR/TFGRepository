import { useEffect, useState, useRef } from "react";
import { useUser } from "../../../context/user/useUser";
import { translations } from "../../../utils/i18n";
import { getUserSurveyStatuses } from "../../../api/surveys";
import { useNavigate, useParams } from "react-router-dom";
import { useQuery } from "@tanstack/react-query";
import { ROUTES } from "../../../routes/routes";
import { useErrorHandler } from "../../../hooks/useErrorHandler";
import { HttpError } from "../../../api/apiClient";
import { useSurveyLocalization } from "../../../hooks/useSurveyLocalization";
import "../styles/surveyStyles.css";


export function SurveyIntroPage() {

    const { surveyId } = useParams();
    const { userId, preferredLanguage } = useUser();
    const t = translations[preferredLanguage];
    const navigate = useNavigate();
    const { handle } = useErrorHandler();
    const { getLocalizedName } = useSurveyLocalization();

    const { data, isLoading, isError } = useQuery({
        queryKey: ["userSurveyStatuses", userId],
        queryFn: () => getUserSurveyStatuses(userId!),
        enabled: !!userId,
    });

    const volumeTestAudio = new URL("../components/audio/volume-test.mp3", import.meta.url).href;

    const audioRef = useRef(null);

    const surveys = data?.userSurveyStatuses ?? [];

    const survey = surveys.find(s => String(s.surveyId) === surveyId);

    useEffect(() => {
        if (!isLoading && !isError && userId && surveyId && !survey) {

            // Throw SURVEY_NOT_FOUND error manually
            const error = new HttpError(
                `Survey with id ${surveyId} was not found`,
                404,
                "SURVEY_NOT_FOUND"
            );
            handle(error);
        }
    }, [isLoading, isError, userId, surveyId, survey, handle]);

    if (isLoading) return <div className="container">{t.loading}</div>;

    if (isError || !survey) return <div className="container">{t.loading}</div>;

    function handleStartSurvey() {

        navigate(ROUTES.SURVEY_ITERATION(survey.surveyId));

    }

    return (
        <div className="container">
            <div className="card">


                <h2 className="title">
                    {getLocalizedName(survey)}
                </h2>

                <div style={{ marginBottom: 20 }}>
                    <audio
                        controls
                        preload="auto"
                        style={{ width: "100%" }}
                    >
                        <source src={volumeTestAudio} type="audio/mpeg" />
                    </audio>

                    <p style={{ marginTop: 8, fontSize: "1rem", color: "#666", textAlign: "justify", hyphens: "auto", justifyContent: "center", display: "flex", alignItems: "center" }}>
                        {t.volumeTestInfo}
                    </p>
                </div>

                <p style={{ whiteSpace: "pre-line", marginBottom: 20, textAlign: "justify", hyphens: "auto" }}>
                    {t.surveyInstructions}
                </p>

                <button onClick={handleStartSurvey} className="btn">
                    {t.startSurvey}
                </button>

            </div>
        </div>
    );
}