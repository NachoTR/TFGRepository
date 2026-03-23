import { useEffect, useState } from "react";
import { useUser } from "../../../context/user/useUser";
import { translations } from "../../../utils/i18n";
import { getUserById, updateUser } from "../../../api/users";
import { getUserSurveyStatuses } from "../../../api/surveys";
import { useNavigate, useParams } from "react-router-dom";
import { useQuery } from "@tanstack/react-query";
import { ROUTES } from "../../../routes/routes";


export function SurveyIntroPage() {

    const { surveyId } = useParams();
    const { userId, preferredLanguage } = useUser();
    const t = translations[preferredLanguage];
    const navigate = useNavigate();

    function handleStartSurvey() {

        navigate(ROUTES.SURVEY_ITERATION(survey.surveyId));

    }

    const { data, isLoading, isError } = useQuery({
        queryKey: ["userSurveyStatuses", userId],
        queryFn: () => getUserSurveyStatuses(userId!),
        enabled: !!userId,
    });

    const surveys = data?.userSurveyStatuses ?? [];

    const survey = surveys.find(s => String(s.surveyId) === surveyId);

    if (isLoading) return <div className="container">{t.loading}</div>;

    if (isError) return <div className="container"></div>;

    return (
        <div className="container">
            <div className="card">


                <h2 className="title">
                    {survey.title}
                </h2>


                <p style={{ whiteSpace: "pre-line", marginBottom: 20 }}>
                    {t.surveyInstructions}
                </p>

                <button onClick={handleStartSurvey} className="btn">
                    {t.startSurvey}
                </button>

            </div>
        </div>
    );
}