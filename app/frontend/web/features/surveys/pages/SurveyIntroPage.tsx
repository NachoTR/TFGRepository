import { useEffect, useState } from "react";
import { getSurveyIntro } from "../../../api/surveys";
import { useUser } from "../../../context/user/useUser";
import { translations } from "../../../utils/i18n";
import { getUserById, updateUser } from "../../../api/users";
import { useNavigate } from "react-router-dom";
import LanguageSelector from "../../../shared/components/LanguageSelector";
import Button from "../../../shared/components/Button";


interface Props {
    surveyId: number;
}

export function SurveyIntroPage({ surveyId }: Props) {

    const { userId, preferredLanguage } = useUser();
    const t = translations[preferredLanguage];
    const navigate = useNavigate();

    const [survey, setSurvey] = useState<any>(null);
    const [listeningMethod, setListeningMethod] = useState<string>("");

    useEffect(() => {

        async function load() {

            const surveyData = await getSurveyIntro(surveyId);
            setSurvey(surveyData);

            if (userId) {

                const user = await getUserById(userId);

                if (user?.listeningMethod) {
                    setListeningMethod(user.listeningMethod);
                }
            }
        }

        load();

    }, [surveyId, userId]);

    async function handleListeningMethodChange(method: string) {
       setListeningMethod(method);
    }

    async function handleStartSurvey() {

        if (userId) {
            await updateUser(userId, {
                listeningMethod
            });
        }

      
    }

    if (!survey) {
        return <div>{ t.loading}</div>;
    }

    return (
        <div className="container">
            <div className="card">

                
                <LanguageSelector />

                
                <h2 className="text-lg font-semibold mb-4">
                    {survey.surveyTitle}
                </h2>

               
                <audio
                    src={survey.originalAudioUrl}
                    controls
                    autoPlay
                    style={{ width: "100%", marginBottom: 20 }}
                />

              
                <p style={{ whiteSpace: "pre-line", marginBottom: 20 }}>
                    {t.surveyInstructions}
                </p>

                
                <div className="mb-4">
                    <label className="block mb-2 font-medium">{t.listeningMethodLabel}</label>
                    <select
                        value={listeningMethod}
                        onChange={(e) => handleListeningMethodChange(e.target.value)}
                        className="border rounded px-2 py-1 w-full"
                    >
                        <option value="headphones">{t.headphones}</option>
                        <option value="external_speakers">{t.speakers}</option>
                        <option value="other">{t.other}</option>
                    </select>
                </div>

                
                <Button onClick={handleStartSurvey}>
                    {t.startSurvey}
                </Button>

            </div>
        </div>
    );
}