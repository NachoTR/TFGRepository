import { useUser } from "../context/user/useUser";

export function useSurveyLocalization() {

    const { preferredLanguage } = useUser();
  
    function getLocalizedName(survey: any) {
        switch (preferredLanguage) {
            case "es": return survey.titleEs;
            case "en": return survey.titleEn;
            case "va": return survey.titleVa;
            default: return survey.titleEs;
        }
    }

    return { getLocalizedName };
}

