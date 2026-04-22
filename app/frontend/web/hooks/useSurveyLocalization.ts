import { useUser } from "../context/user/useUser";

export function useSurveyLocalization() {

    const { preferredLanguage } = useUser();
  
    function getLocalizedName(survey: any) {
        return preferredLanguage === "es" ? survey.titleEs : survey.titleEn;
    }

    return { getLocalizedName };
}

