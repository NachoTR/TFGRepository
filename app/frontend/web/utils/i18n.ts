export type Language = "es" | "en";

type TranslationKeys = {
    title: string;
    attendanceLabel: string;
    genresLabel: string;
    consentText: string;
    submit: string;
    acceptConsent: string;
    consentNotAcceptedWarning: string;
    accountCreatedTitle: string;
    accountCreatedDescription: string;
    loading: string;

    // Main menu
    mainMenuTitle: string;
    surveyAlreadyCompletedWarning: string;
    mainMenuAllSurveysCompleted: string;
    statusLabels: {
        "not-completed": string;
        "in-progress": string;
        "completed": string;
    }
    mainMenuSuggestion: string;

    // Edit profile text
    editTitle: string;
    deleteButton: string;
    updateButton: string;
    deleteWarning: string;

    //Survey intro text
    surveyInstructions: string
    listeningMethodLabel: string
    headphones: string
    speakers: string
    other: string
    startSurvey: string
    volumeTestInfo: string 

    //Survey iteration text
    surveyComparisonTitle: string;
    selectionInstruction: string;
    preferThis: string;
    iteration: string;
    cancelSurveyConfirm: string;
    previousComparison: string;
    nextComparison: string;
    cancelSurvey: string;
    stopAndMute: string;

    // Error handling text
    surveyNotFound: string;
    invalidSurveyId: string;
    userNotFound: string;
    serverError: string;

    pageNotFound: string
    anotherTabOpen: string
};

export const translations: Record<Language, TranslationKeys> = {
    es: {

        pageNotFound: "Página no encontrada",
        anotherTabOpen: "Solo puede haber una pestaña abierta de esta aplicación",

        title: "Crear cuenta",
        attendanceLabel: "Frecuencia anual de asistencia a conciertos",
        genresLabel: "¿Qué géneros musicales/instrumentos prefiere escuchar?",
        consentText: `Los datos introducidos (preferencias de género musical/instrumento y respuestas a las encuestas, en las cuales únicamente se indica el orden de preferencia de una serie de audios) se almacenan asociados a un identificador técnico aleatorio (UUID). Este identificador permite recordar tus respuestas y evitar duplicados sin necesidad de crear una cuenta con email. Estos datos se utilizan exclusivamente con fines de investigación académica en el marco de un Trabajo de Fin de Grado (TFG), así como para mejorar la experiencia de usuario mostrando primero en el menú principal las encuestas de los géneros/instrumentos que el usuario prefiere. No se utilizan para fines publicitarios ni se ceden a terceros. El usuario puede eliminar sus datos en cualquier momento desde la aplicación, siempre y cuando no borre el almacenamiento local del navegador asociado a esta página.  Si crea su cuenta en una sesión en modo incógnito/privado, al cerrar dicha sesión perderá el acceso a su cuenta y no podrá recuperar sus respuestas.`,
        submit: "Guardar",
        acceptConsent: "Aceptar consentimiento",
        consentNotAcceptedWarning: "Debes aceptar el consentimiento para crear una cuenta.",
        accountCreatedTitle: "Cuenta creada correctamente",
        accountCreatedDescription:
            "Tus preferencias han sido guardadas. Tu identificador es:",

        loading: "Cargando...",
        deleteWarning: "Eliminar la cuenta borrará toda la información obtenida en las encuestas y sus preferencias musicales/de instrumentos. Esta información es importante para la investigación. ¿Está seguro de que desea continuar?",

        // Main menu
        mainMenuTitle: "Menú principal",
        mainMenuSuggestion: "Para maximizar la obtención de información relevante para el TFG, le sugerimos realizar las encuestas no completadas en el siguiente orden (dicho orden puede variar al entrar de nuevo en la página). Puede realizar tantas encuestas como desee. Cada una que complete aporta más información valiosa para la investigación.",
        mainMenuAllSurveysCompleted: "Ha completado todas las encuestas. ¡Muchas gracias por su participación!",
        surveyAlreadyCompletedWarning:
            "Ya realizó esta encuesta. ¿Está seguro de que quiere volver a hacerla? Los resultados anteriores se mantendrán a menos que finalice por completo el nuevo intento.",
        statusLabels: {
            "not-completed": "No iniciada",
            "in-progress": "En progreso",
            "completed": "Completada",
        },

        // Edit profile text
        editTitle: "Editar cuenta",
        deleteButton: "Eliminar cuenta",
        updateButton: "Actualizar datos",


        //Survey intro text
        surveyInstructions: `A continuación, se le mostrará un máximo de 5 pares de comparaciones (mínimo 4) donde en cada una deberá elegir cuál de las dos versiones de un mismo audio, reproducido en diferentes entornos acústicos, prefiere. Todas las grabaciones se repiten al menos una vez para poder obtener el orden de preferencia. Para resultados más fiables, intenta realizar la encuesta en un entorno tranquilo y sin ruido de fondo. Ajusta el volumen a un nivel cómodo y si es posible, utiliza auriculares o altavoces externos de buena calidad para escuchar las pistas de audio.`,
        listeningMethodLabel: "Método de escucha",
        headphones: "Auriculares",
        speakers: "Altavoces",
        other: "Otro",
        startSurvey: "Acceder a encuesta",
        volumeTestInfo: "(Este audio es solo una referencia para ajustar el volumen. No está relacionado con la encuesta.)",

        //Survey iteration text
        surveyComparisonTitle: "Seleccione qué versión prefiere",
        selectionInstruction: "Seleccione uno de los círculos para escuchar una de las versiones de la canción. Una vez tenga claro cuál prefiere, pulse el botón de comparación siguiente (o seleccione comparación anterior si se equivocó)",
        preferThis: "Prefiero este",
        iteration: "Iteración",
        cancelSurveyConfirm: "¿Estás seguro de que deseas cancelar la encuesta? Se perderá todo el progreso.",
        previousComparison: "← Comparación anterior",
        nextComparison: "Siguiente comparación →",
        cancelSurvey: "Cancelar encuesta",
        stopAndMute: "Detener y silenciar",

        // Error handling text
        surveyNotFound: "Encuesta no encontrada. Se le reenviará al menú principal.",
        invalidSurveyId: "ID de encuesta no válido. Se le reenviará al menú principal.",
        userNotFound: "No se pudo encontrar al usuario autentificado. Se le reenviará a la página de creación de cuenta.",
        serverError: "Hubo un error en el servidor. Por favor, cierre la ventana y abra la página web de nuevo.",

    },
    en: {

        pageNotFound: "Page not found",
        anotherTabOpen: "Only one tab of this application can be open",

        title: "Create account",
        attendanceLabel: "Annual concert attendance frequency",
        genresLabel: "Which musical genres/instruments do you prefer to listen?",
        consentText: `The data provided (musical genre/instrument preferences and survey responses, in which only the order of preference of a set of audio samples is indicated) are stored and associated with a randomly generated technical identifier (UUID). This identifier allows the application to remember your responses and prevent duplicate submissions without requiring the creation of an account with an email address. These data are used exclusively for academic research purposes as part of a Bachelor’s Thesis, as well as to improve the user experience by showing first, on the main menu, surveys related to the user’s preferred musical genres/instruments. They are not used for advertising purposes nor shared with third parties. The user may delete their data at any time from within the application, as long as it does not clear the browser's local storage associated with this page. If you create your account in an incognito/private browsing session, closing that session will cause you to lose access to your account and you will not be able to recover your responses.`,
        submit: "Save",
        acceptConsent: "Accept consent",
        consentNotAcceptedWarning: "You must accept the consent to create an account.",
        accountCreatedTitle: "Account successfully created",
        accountCreatedDescription:
            "Your preferences have been saved. Your identifier is:",

        loading: "Loading...",
        deleteWarning: "Deleting your account will erase all collected information and your musical/instrument preferences.This information is valuable for the research. Are you sure you want to continue?",

        // Main menu
        mainMenuTitle: "Main menu",
        mainMenuSuggestion: "To maximize the retrieval of relevant information for the Bachelor's Thesis, we suggest completing the uncompleted surveys in the following order (this order may change each time you enter the page). You may complete as many surveys as you wish. Each one you complete provides more valuable information for the research.",
        mainMenuAllSurveysCompleted: "You have completed all surveys. Thank you very much for your participation!",
        surveyAlreadyCompletedWarning:
            "You have already completed this survey. Are you sure you want to take it again? Previous results will be kept unless you fully complete the new attempt.",
        statusLabels: {
            "not-completed": "Not started",
            "in-progress": "In progress",
            "completed": "Completed",
        },

        // Edit profile text
        editTitle: "Edit account",
        deleteButton: "Delete account",
        updateButton: "Update data",

        // Survey intro text
        surveyInstructions: `Next, you will be shown a maximum of 5 comparisons (a minimum of 4), and for each one, you must choose which of the two versions of the same audio, played in different acoustic environments, you prefer. All recordings are shown at least twice to obtain the preference order. For more reliable results, try to complete the survey in a quiet environment without background noise. Adjust the volume to a comfortable level and if it is possible, use good quality headphones or external speakers to listen to the tracks.`,
        listeningMethodLabel: "Listening method",
        headphones: "Headphones",
        speakers: "Speakers",
        other: "Other",
        startSurvey: "Access to survey",
        volumeTestInfo: "(This audio is only a reference to adjust the volume. It is not related to the survey.)",

        //Survey iteration text
        surveyComparisonTitle: "Select which version you prefer",
        selectionInstruction: "Select one of the circles to listen to one of the versions of the song. Once you know which one you prefer, press the next comparison button (or select previous comparison if you made a mistake)",
        preferThis: "I prefer this one",
        iteration: "Iteration",
        cancelSurveyConfirm: "Are you sure you want to cancel the survey? All progress will be lost.",
        previousComparison: "← Previous comparison",
        nextComparison: "Next comparison →",
        cancelSurvey: "Cancel survey",
        stopAndMute: "Stop and mute",

        // Error handling text
        surveyNotFound: "Survey not found. You will be redirected to the main menu",
        invalidSurveyId: "Invalid survey ID. You will be redirected to the main menu.",
        userNotFound: "Authenticated user could not be found. You will be redirected to the account creation page.",
        serverError: "There was an error in the server. Please, close this tab and open the web page again.",
    },
};