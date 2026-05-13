import { useNavigate } from "react-router-dom";
import { ROUTES } from "../routes/routes";
import { useUser } from "../context/user/useUser";
import { translations } from "../utils/i18n";
import { HttpError } from "../api/apiClient";

export function useErrorHandler() {
    const navigate = useNavigate();
    const { preferredLanguage, setUserId } = useUser();
    const t = translations[preferredLanguage];

    function handle(error: unknown) {
        if (!(error instanceof HttpError)) {
            alert(t.serverError);
            return;
        }

        switch (error.errorCode) {
            case "SURVEY_NOT_FOUND":
                alert(t.surveyNotFound);
                navigate(ROUTES.MAIN_MENU);
                break;

            case "INVALID_SURVEY_ID":
                alert(t.invalidSurveyId);
                navigate(ROUTES.MAIN_MENU);
                break;

            case "USER_NOT_FOUND":
                alert(t.userNotFound);
                setUserId(null);
                navigate(ROUTES.CREATE_ACCOUNT);
                break;

            case "UNEXPECTED_ERROR":
            default:
                navigate(ROUTES.ERROR);
                break;


        }
    }

    return { handle };
}