export const ROUTES = {
    CREATE_ACCOUNT: "/",
    MAIN_MENU: "/main-menu",
    SURVEY_INTRO: (surveyId: number) => `/survey/${surveyId}/survey-intro/`,
    SURVEY_INTRO_BASE: "/survey/:surveyId/survey-intro/",
    NOT_FOUND: "*",
};