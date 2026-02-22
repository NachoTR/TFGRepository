export type Language = "es" | "en";

type TranslationKeys = {
    title: string;
    attendanceLabel: string;
    genresLabel: string;
    consentText: string;
    submit: string;
    languageToggle: string;
    acceptConsent: string;
    accountCreatedTitle: string;
    accountCreatedDescription: string;
};

export const translations: Record<Language, TranslationKeys> = {
    es: {
        title: "Crear cuenta",
        attendanceLabel: "Frecuencia anual de asistencia a conciertos",
        genresLabel: "¿Qué géneros musicales prefiere?",
        consentText: `Al participar en esta encuesta acepto...`,
        submit: "Guardar",
        languageToggle: "Idioma",
        acceptConsent: "Aceptar consentimiento",
        accountCreatedTitle: "Cuenta creada correctamente",
        accountCreatedDescription:
            "Tus preferencias han sido guardadas. Tu identificador es:",
    },
    en: {
        title: "Create account",
        attendanceLabel: "Annual concert attendance frequency",
        genresLabel: "Which musical genres do you prefer?",
        consentText: `By participating in this survey I consent...`,
        submit: "Save",
        languageToggle: "Language",
        acceptConsent: "Accept consent",
        accountCreatedTitle: "Account successfully created",
        accountCreatedDescription:
            "Your preferences have been saved. Your identifier is:",
    },
};