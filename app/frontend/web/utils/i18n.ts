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

    // Edit profile text
    editTitle: string;
    deleteButton: string;
    updateButton: string;
    deleteWarning: string;
};

export const translations: Record<Language, TranslationKeys> = {
    es: {
        title: "Crear cuenta",
        attendanceLabel: "Frecuencia anual de asistencia a conciertos",
        genresLabel: "¿Qué géneros musicales prefiere?",
        consentText: `Al participar en esta encuesta acepto que mis respuestas en las encuestas, junto con información sobre mis gustos musicales y mi frecuencia de asistencia a conciertos, sean utilizadas con fines estadísticos y de investigación académica en el marco de un Trabajo de Fin de Grado(TFG).

Los datos se almacenarán asociados a un identificador técnico(UUID) únicamente para evitar respuestas duplicadas y permitir el análisis por perfiles musicales.

Mis datos no se utilizarán con fines publicitarios ni se cederán a terceros. Podré solicitar la eliminación de mi cuenta y/ o mis datos en cualquier momento desde la aplicación.`,
        submit: "Guardar",
        languageToggle: "Idioma",
        acceptConsent: "Aceptar consentimiento",
        accountCreatedTitle: "Cuenta creada correctamente",
        accountCreatedDescription:
            "Tus preferencias han sido guardadas. Tu identificador es:",


        // Edit profile text
        editTitle: "Editar cuenta",
        deleteButton: "Eliminar cuenta",
        updateButton: "Actualizar datos",
        deleteWarning: "Esta acción es irreversible. ¿Deseas continuar?",
    },
    en: {
        title: "Create account",
        attendanceLabel: "Annual concert attendance frequency",
        genresLabel: "Which musical genres do you prefer?",
        consentText: `By participating in this survey I consent to my responses on the surveys, together with information about my musical tastes and my concert attendance frequency, being used for statistical and academic research purposes within the scope of a final degree project.

The data will be stored associated with a technical identifier (UUID) solely to prevent duplicate responses and to allow analysis by musical profiles.

My data will not be used for advertising purposes nor will it be shared with third parties. I may request the deletion of my account and/or my data at any time from the application.`,
        submit: "Save",
        languageToggle: "Language",
        acceptConsent: "Accept consent",
        accountCreatedTitle: "Account successfully created",
        accountCreatedDescription:
            "Your preferences have been saved. Your identifier is:",


        // Edit profile text
        editTitle: "Edit account",
        deleteButton: "Delete account",
        updateButton: "Update data",
        deleteWarning: "This action is irreversible. Do you want to continue?",
    },
};