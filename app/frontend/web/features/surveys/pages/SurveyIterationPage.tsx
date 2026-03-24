import { useState, useRef, useEffect } from "react";
import { useParams, useNavigate } from "react-router-dom";
import { useUser } from "../../../context/user/useUser";
import { translations } from "../../../utils/i18n";
import { getNextComparison, recordChoice, goBack, cancelSurveyProgress } from "../../../api/surveys";
import { ROUTES } from "../../../routes/routes";
import "../styles/surveyStyles.css";

// Css styles
const BUTTON_BASE_STYLE: React.CSSProperties = {
    flex: "1 1 45%",
    minWidth: "140px",
    minHeight: "48px",
    width: "calc(50% - 6px)",
    boxSizing: "border-box",
    whiteSpace: "nowrap",
    textAlign: "center",
    padding: "8px 10px",
    lineHeight: "1.2",
    fontSize: "clamp(12px, 3vw, 16px)",
    overflowWrap: "break-word",
    overflow: "hidden",
    textOverflow: "ellipsis",
};

const RADIO_ROW_STYLE: React.CSSProperties = {
    display: "flex",
    alignItems: "center",
};

const SELECTED_LABEL_STYLE: React.CSSProperties = {
    fontSize: "20px",
    fontWeight: 500,
    whiteSpace: "nowrap",
    userSelect: "none",
};

const UNSELECTED_LABEL_COLOR = "rgba(0,0,0,0)";
const SELECTED_LABEL_COLOR = "#000";

const PRIMARY_SELECTION_STYLE: React.CSSProperties = {
    marginBottom: "1rem",
};

export default function SurveyIterationPage() {

    const { surveyId } = useParams();
    const { userId, preferredLanguage } = useUser();
    const t = translations[preferredLanguage];
    const navigate = useNavigate();
    const [left, setLeft] = useState<any>(null);
    const [right, setRight] = useState<any>(null);
    const [selected, setSelected] = useState<"left" | "right" | null>(null);
    const [currentIteration, setCurrentIteration] = useState(1);
    const [isLoading, setIsLoading] = useState(false);
    const [buttonsLocked, setButtonsLocked] = useState(false);

    // Refs for the currently playing audios
    const audioLeftRef = useRef<HTMLAudioElement>(null);
    const audioRightRef = useRef<HTMLAudioElement>(null);

    // Refs for preloading the NEXT comparison pair
    const preloadLeftRef = useRef<HTMLAudioElement>(null);
    const preloadRightRef = useRef<HTMLAudioElement>(null);

    const internalNavigationRef = useRef(false);

    // Ref used to keep the playback time when switching between comparisons
    // This allows the next pair of audios to start at the same timestamp
    const sharedTimeRef = useRef<number>(0);

    // Flag to detect seamless forward transitions (NEXT only)
    const seamlessRef = useRef(false);

    if (!surveyId) {
        return <div className="container"><div className="card">{t.loading}</div></div>;
    }
    const numSurveyId = Number(surveyId);

    // Save current playback time for continuity
    const captureCurrentTime = () => {

        const leftAudio = audioLeftRef.current;
        const rightAudio = audioRightRef.current;
        if (!leftAudio || !rightAudio) return;
        sharedTimeRef.current = Math.max(leftAudio.currentTime, rightAudio.currentTime);

    };

    const loadPair = async () => {

        const data = await getNextComparison(numSurveyId, userId);

        // Store current playback time so the previous comparison resumes seamlessly
        captureCurrentTime();

        // SEAMLESS TRANSITION LOGIC (eliminates jarring pause on NEXT)
        // The preload elements were already fully buffered in the previous step.
        // When the new pair matches exactly what was preloaded, we swap the DOM
        // references so the pre-buffered audio becomes the active player.
        const isSeamlessSwitch =
            internalNavigationRef.current &&
            preloadLeftRef.current &&
            preloadRightRef.current &&
            preloadLeftRef.current.src &&
            preloadLeftRef.current.src === (data.leftAudioUrl || "") &&
            preloadRightRef.current.src === (data.rightAudioUrl || "");

        if (isSeamlessSwitch) {
            const leftAudio = audioLeftRef.current;
            const rightAudio = audioRightRef.current;
            if (leftAudio) leftAudio.pause();
            if (rightAudio) rightAudio.pause();

            // Swap: preloaded (already ready) becomes the active player
            [audioLeftRef.current, preloadLeftRef.current] = [preloadLeftRef.current, audioLeftRef.current];
            [audioRightRef.current, preloadRightRef.current] = [preloadRightRef.current, audioRightRef.current];

            seamlessRef.current = true;
        }

        // Preload the pair AFTER the current one (using the swapped preload slot)
        if (data.hasNext && preloadLeftRef.current && preloadRightRef.current) {
            preloadLeftRef.current.src = data.nextLeftUrl || "";
            preloadRightRef.current.src = data.nextRightUrl || "";
            preloadLeftRef.current.load();
            preloadRightRef.current.load();
        }

        setLeft(data.leftAudioUrl);
        setRight(data.rightAudioUrl);
        setCurrentIteration(data.currentIteration);

        // If page just loaded, do not auto-select
        if (internalNavigationRef.current) {
            setSelected("left");
        } else {
            setSelected(null);
        }

        internalNavigationRef.current = false;

    };

    // Lock buttons until next pair are ready
    const lockButtons = () => {
        setButtonsLocked(true);
        setTimeout(() => setButtonsLocked(false), 1250);
    };

    // Initial load
    useEffect(() => {
        setIsLoading(true);
        loadPair()
            .then(() => setIsLoading(false))
            .catch(() => setIsLoading(false));
    }, [userId, surveyId]);

    // Logic to go to previous iteration
    const handleGoBack = async () => {

        // First iteration has no "previous" -> ignore back navigation
        if (currentIteration <= 1) return;
        lockButtons();
        setIsLoading(true);
        await goBack(numSurveyId, userId);
        internalNavigationRef.current = true;
        loadPair()
            .then(() => setIsLoading(false))
            .catch(() => setIsLoading(false));
    };

    // Listen to browser back buttons and trigger goBack logic (only if not on the first iteration, otherwise we let the browser handle it normally)
    useEffect(() => {
        const handlePopState = () => handleGoBack();
        window.addEventListener("popstate", handlePopState);
        return () => window.removeEventListener("popstate", handlePopState);
    }, [currentIteration]);

    // Remove timestamps when page closes or refreshes
    useEffect(() => {
        const handleBeforeUnload = () => {
            if (left) localStorage.removeItem(`audioTime_${left}`);
            if (right) localStorage.removeItem(`audioTime_${right}`);
        };
        window.addEventListener("beforeunload", handleBeforeUnload);
        return () => window.removeEventListener("beforeunload", handleBeforeUnload);
    }, [left, right]);

    // Update audio sources when left/right URLs change
    useEffect(() => {
        const leftEl = audioLeftRef.current;
        const rightEl = audioRightRef.current;
        if (!leftEl || !rightEl || !left || !right) return;

        // SEAMLESS PATH: skip all src/load operations (pre-buffered element already ready)
        if (seamlessRef.current) {
            // Swap done -> adjust volume and sync time to the last captured timestamp for continuity
            const time = sharedTimeRef.current ?? 0;
            leftEl.currentTime = time;
            rightEl.currentTime = time;

            // Apply volume based on current selection (fade out the unselected one)
            leftEl.volume = selected === "left" ? 1.0 : 0.0;
            rightEl.volume = selected === "right" ? 1.0 : 0.0;

            // Make sure any paused element starts playing (can happen if user switched selection while paused)
            if (selected !== null) {
                if (leftEl.paused) leftEl.play().catch(() => { });
                if (rightEl.paused) rightEl.play().catch(() => { });
            }

            seamlessRef.current = false;
            return;
        }

        // NORMAL PATH (initial load or goBack)
        // 1. Pause both first
        leftEl.pause();
        rightEl.pause();
        // 2. Change source
        leftEl.src = left;
        rightEl.src = right;
        // 3. Force load (important in many browsers)
        leftEl.load();
        rightEl.load();

        leftEl.volume = selected === "left" ? 1.0 : 0.0;
        rightEl.volume = selected === "right" ? 1.0 : 0.0;

        // Wait until we can actually play before setting time & playing
        const onCanPlay = () => {
            const time = sharedTimeRef.current ?? 0;
            leftEl.currentTime = time;
            rightEl.currentTime = time;
            leftEl.muted = selected !== "left";
            rightEl.muted = selected !== "right";
            // Only auto-play if a selection is active (prevents automatic muted playback on initial page entry)
            if (selected !== null) {
                leftEl.play().catch(() => { });
                rightEl.play().catch(() => { });
            }
            leftEl.removeEventListener("canplay", onCanPlay);
            rightEl.removeEventListener("canplay", onCanPlay);
        };

        leftEl.addEventListener("canplay", onCanPlay, { once: true });
        rightEl.addEventListener("canplay", onCanPlay, { once: true });

        // Immediate trigger if already ready
        if (leftEl.readyState >= 2) onCanPlay();
        if (rightEl.readyState >= 2) onCanPlay();
    }, [left, right, selected]);

    // Handle mute / play logic when selection changes
    useEffect(() => {
        const leftAudio = audioLeftRef.current;
        const rightAudio = audioRightRef.current;
        if (!leftAudio || !rightAudio) return;

        if (!selected) {
            // Nothing selected -> pause both
            leftAudio.pause();
            rightAudio.pause();
            leftAudio.volume = 0;
            rightAudio.volume = 0;
            return;
        }

        if (leftAudio.paused) {
            leftAudio.currentTime = sharedTimeRef.current;
            leftAudio.play().catch(() => { });
        }
        if (rightAudio.paused) {
            rightAudio.currentTime = sharedTimeRef.current;
            rightAudio.play().catch(() => { });
        }

        // Adjust volume depending on user selection (fade out the unselected one)
        leftAudio.volume = selected === "left" ? 1.0 : 0.0;
        rightAudio.volume = selected === "right" ? 1.0 : 0.0;
    }, [selected]);

    const handleSelect = (side: "left" | "right") => {

        const leftAudio = audioLeftRef.current;
        const rightAudio = audioRightRef.current;
        if (!leftAudio || !rightAudio) return;

        // Save current time for seamless continuity when switching selections
        sharedTimeRef.current = Math.max(leftAudio.currentTime, rightAudio.currentTime);
        setSelected(side);

        // Apply volume change and inmediate play
        if (side === "left") {
            rightAudio.pause();
            leftAudio.currentTime = sharedTimeRef.current;
            leftAudio.volume = 1;
            rightAudio.volume = 0;
            leftAudio.play().catch(() => { });
        } else {
            leftAudio.pause();
            rightAudio.currentTime = sharedTimeRef.current;
            rightAudio.volume = 1;
            leftAudio.volume = 0;
            rightAudio.play().catch(() => { });
        }
    };

    const handleNext = async () => {
        if (!selected || !left || !right) return;
        lockButtons();
        setIsLoading(true);
        const data = await recordChoice(numSurveyId, userId, {
            preferRight: selected === "right",
        });
        if (data === true) {
            navigate(ROUTES.MAIN_MENU);
        } else {
            internalNavigationRef.current = true;
            loadPair()
                .then(() => setIsLoading(false))
                .catch(() => setIsLoading(false));
        }
    };

    const handleCancel = async () => {
        if (!window.confirm(t.cancelSurveyConfirm)) return;
        lockButtons();
        setIsLoading(true);
        await cancelSurveyProgress(numSurveyId, userId);
        navigate(ROUTES.MAIN_MENU);
    };

    const handleStopAndMute = () => {
        if (audioLeftRef.current) {
            audioLeftRef.current.pause();
            audioLeftRef.current.volume = 0;
        }
        if (audioRightRef.current) {
            audioRightRef.current.pause();
            audioRightRef.current.volume = 0;
        }
        setSelected(null);
    };

    if (!left || !right) {
        return <div className="container"><div className="card">{t.loading}</div></div>;
    }

    const isInputDisabled = isLoading || buttonsLocked;
    const radioOpacity = isInputDisabled ? 0.6 : 1;

    const actionButtonStyle = (
        disabled: boolean,
        extra: React.CSSProperties = {}
    ): React.CSSProperties => ({
        ...BUTTON_BASE_STYLE,
        opacity: disabled ? 0.6 : 1,
        cursor: disabled ? "not-allowed" : "pointer",
        ...extra,
    });

    return (
        <div className="container">
            <div className="card relative">
                    <div className="transition-opacity duration-200">
                      
                        <h2 className="title">
                            {t.surveyComparisonTitle}
                        </h2>
                        <p style={{ fontSize: "20px", marginBottom: "24px" }}>
                            {`${t.iteration} ${currentIteration}/5`}
                        </p>
                        <div style={{ display: "flex", flexDirection: "column", gap: "2.5rem", marginTop: "2rem", marginBottom: "4rem" }}>
                            {/* Preload elements - hidden */}
                            <audio ref={preloadLeftRef} preload="auto" style={{ display: "none" }} />
                            <audio ref={preloadRightRef} preload="auto" style={{ display: "none" }} />

                            <div style={{ display: "flex", flexDirection: "column", alignItems: "center" }}>
                                <audio ref={audioLeftRef} loop style={PRIMARY_SELECTION_STYLE} />
                                <div style={{ ...RADIO_ROW_STYLE, opacity: radioOpacity }}>
                                    <input
                                        type="radio"
                                        checked={selected === "left"}
                                        onChange={() => handleSelect("left")}
                                        disabled={isInputDisabled}
                                        style={{ marginRight: "0.7rem", transform: "scale(1.9)" }}
                                    />
                                    <span
                                        style={{
                                            ...SELECTED_LABEL_STYLE,
                                            color: selected === "left" ? SELECTED_LABEL_COLOR : UNSELECTED_LABEL_COLOR,
                                        }}
                                    >
                                        {t.preferThis}
                                    </span>
                                </div>
                            </div>

                            <div style={{ display: "flex", flexDirection: "column", alignItems: "center" }}>
                                <audio ref={audioRightRef} loop style={PRIMARY_SELECTION_STYLE} />
                                <div style={{ ...RADIO_ROW_STYLE, opacity: radioOpacity }}>
                                    <input
                                        type="radio"
                                        checked={selected === "right"}
                                        onChange={() => handleSelect("right")}
                                        disabled={isInputDisabled}
                                        style={{ marginRight: "0.7rem", transform: "scale(1.9)" }}
                                    />
                                    <span
                                        style={{
                                            ...SELECTED_LABEL_STYLE,
                                            color: selected === "right" ? SELECTED_LABEL_COLOR : UNSELECTED_LABEL_COLOR,
                                        }}
                                    >
                                        {t.preferThis}
                                    </span>
                                </div>
                            </div>
                        </div>

                        <div
                            style={{
                                display: "flex",
                                flexWrap: "wrap",
                                justifyContent: "center",
                                gap: "24px",
                                marginTop: "24px",
                                maxWidth: "800px",
                                marginLeft: "auto",
                                marginRight: "auto",
                            }}
                        >
                            <button
                                onClick={handleGoBack}
                                disabled={currentIteration <= 1 || buttonsLocked || isLoading}
                                className="btn px-2.5 py-1"
                                style={actionButtonStyle(currentIteration <= 1 || buttonsLocked || isLoading)}
                            >
                                {t.previousComparison}
                            </button>
                            <button
                                onClick={handleNext}
                                disabled={!selected || buttonsLocked || isLoading}
                                className="btn px-2.5 py-1"
                                style={actionButtonStyle(!selected || buttonsLocked || isLoading)}
                            >
                                {t.nextComparison}
                            </button>
                            <button
                                onClick={handleStopAndMute}
                                disabled={!selected || buttonsLocked || isLoading}
                                className="yellowbtn px-2.5 py-1"
                                style={actionButtonStyle(!selected || buttonsLocked || isLoading)}
                            >
                                {t.stopAndMute}
                            </button>
                            <button
                                onClick={handleCancel}
                                disabled={buttonsLocked || isLoading}
                                className="redbtn px-2.5 py-1"
                                style={actionButtonStyle(buttonsLocked || isLoading)}
                            >
                                {t.cancelSurvey}
                            </button>
                        </div>
                    </div>
                </div>
        </div>
    );
}
