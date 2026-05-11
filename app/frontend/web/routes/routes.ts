export const ROUTES = {
    CREATE_ACCOUNT: "/encuesta",
    MAIN_MENU: "/encuesta/main-menu",
    SURVEY_INTRO: (surveyId: number) => `/encuesta/survey/${surveyId}/survey-intro/`,
    SURVEY_INTRO_BASE: "/encuesta/survey/:surveyId/survey-intro/",
    SURVEY_ITERATION: (surveyId: number) => `/encuesta/survey/${surveyId}/survey-iteration/`,
    SURVEY_ITERATION_BASE: "/encuesta/survey/:surveyId/survey-iteration/",
    NOT_FOUND: "*",
    ERROR: "/encuesta/error",
};