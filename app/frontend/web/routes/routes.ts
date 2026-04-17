export const ROUTES = {
    CREATE_ACCOUNT: "/",
    MAIN_MENU: "/main-menu",
    SURVEY_INTRO: (surveyId: number) => `/survey/${surveyId}/survey-intro/`,
    SURVEY_INTRO_BASE: "/survey/:surveyId/survey-intro/",
    SURVEY_ITERATION: (surveyId: number) => `/survey/${surveyId}/survey-iteration/`,
    SURVEY_ITERATION_BASE: "/survey/:surveyId/survey-iteration/",
    NOT_FOUND: "*",
    ERROR: "/error",
};