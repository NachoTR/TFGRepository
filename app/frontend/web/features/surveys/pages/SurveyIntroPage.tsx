import { useEffect, useState } from "react";
import { useUser } from "../../../context/user/useUser";
import { translations } from "../../../utils/i18n";
import { getUserById, updateUser } from "../../../api/users";
import { useNavigate } from "react-router-dom";
import Button from "../../../shared/components/Button";


interface Props {
    surveyId: number;
    surveyTitle: string;
}

export function SurveyIntroPage({ surveyId , surveyTitle}: Props) {

    const { userId, preferredLanguage } = useUser();
    const t = translations[preferredLanguage];
    const navigate = useNavigate();

    return (
        <div className="container">
            <div className="card">

                
                <h2 className="text-lg font-semibold mb-4">
                    {survey.surveyTitle}
                </h2>

               
                <p style={{ whiteSpace: "pre-line", marginBottom: 20 }}>
                    {t.surveyInstructions}
                </p>

                <Button onClick={handleStartSurvey}>
                    {t.startSurvey}
                </Button>

            </div>
        </div>
    );
}