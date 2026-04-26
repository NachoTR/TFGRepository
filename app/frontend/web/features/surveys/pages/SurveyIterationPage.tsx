import { useState, useRef, useEffect } from "react";
import { useParams, useNavigate } from "react-router-dom";
import { useUser } from "../../../context/user/useUser";
import { translations } from "../../../utils/i18n";
import { getNextComparison, recordChoice, goBack, cancelSurveyProgress, getSurveyAudioUrls } from "../../../api/surveys";
import { ROUTES } from "../../../routes/routes";
import "../styles/surveyStyles.css";
import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";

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

    const queryClient = useQueryClient();
    const [left, setLeft] = useState<any>(null);
    const [right, setRight] = useState<any>(null);
    const [selected, setSelected] = useState<"left" | "right" | null>(null);
    const [currentIteration, setCurrentIteration] = useState(1);
    const [buttonsLocked, setButtonsLocked] = useState(false);

    // Refs for the currently playing audios
    const audioLeftRef = useRef<HTMLAudioElement>(null);
    const audioRightRef = useRef<HTMLAudioElement>(null);

    // Refs for preloading the NEXT comparison pair
    const preloadLeftRef = useRef<HTMLAudioElement>(null);
    const preloadRightRef = useRef<HTMLAudioElement>(null);

    const internalNavigationRef = useRef(false);
    const isFirstLoadRef = useRef(true);

    // Ref used to keep the playback time when switching between comparisons
    // This allows the next pair of audios to start at the same timestamp
    const sharedTimeRef = useRef<number>(0);

    // Flag to detect seamless forward transitions (NEXT only)
    const seamlessRef = useRef(false);

    // ADDED: Timeout and cooldown refs
    const loadingTimeoutRef = useRef<NodeJS.Timeout | null>(null);
    const minTimeElapsedRef = useRef(true);

    // Map from server URL → blob object URL.  Built once per page mount.
    // Using a ref so reads inside callbacks always see the latest value without
    // triggering re-renders.
    const audioCacheRef = useRef<Map<string, string>>(new Map());

    const [initialLoadComplete, setInitialLoadComplete] = useState(false);

    // Resolve a server URL to its cached blob URL.
    // Falls back to the original URL if the cache is not yet populated
    // (e.g. on the very first comparison while blobs are still downloading).
    const resolveUrl = (url: string): string =>
        audioCacheRef.current.get(url) ?? url;

    const [audiosReady, setAudiosReady] = useState(false);

    // Pre-fetch all 4 audio files as blobs on mount.
    // This runs every time surveyId changes (page refresh / navigating between
    // surveys) so the cache is always consistent with the current survey.
    useEffect(() => {
        if (!surveyId) return;

        let cancelled = false;
        const localBlobUrls: string[] = [];

        const prefetchAudios = async () => {
            try {
                const { audioUrls } = await getSurveyAudioUrls(surveyId);

                await Promise.all(
                    audioUrls.map(async (serverUrl) => {
                        if (cancelled) return;
                        try {
                            const res = await fetch(serverUrl);
                            if (!res.ok || cancelled) return;
                            const blob = await res.blob();
                            if (cancelled) return;
                            const blobUrl = URL.createObjectURL(blob);
                            localBlobUrls.push(blobUrl);
                            audioCacheRef.current.set(serverUrl, blobUrl);
                        } catch {
                            // Network failure for one audio: silently ignore,
                            // the server URL fallback in resolveUrl() handles it.
                        }
                    })
                );
            } catch {
                // If the new endpoint is unavailable we degrade gracefully to
                // direct server URLs (original behaviour).
            }
        };

        // Clear any previous survey's cache before starting
        audioCacheRef.current.forEach((blobUrl) => URL.revokeObjectURL(blobUrl));
        audioCacheRef.current = new Map();

        prefetchAudios();

        return () => {
            cancelled = true;
            // Revoke blob URLs created during this mount's prefetch
            localBlobUrls.forEach((u) => URL.revokeObjectURL(u));
            audioCacheRef.current = new Map();
        };
    }, [surveyId]);

    if (!surveyId) {
        return <div className="container"><div className="card">{t.loading}</div></div>;
    }

    const numSurveyId = Number(surveyId);

    // Lock buttons until audios are ready - WITH 1250ms cooldown
    const lockButtons = () => {
        setButtonsLocked(true);
        setAudiosReady(false);

        minTimeElapsedRef.current = false;

        if (loadingTimeoutRef.current) {
            clearTimeout(loadingTimeoutRef.current);
        }

        loadingTimeoutRef.current = setTimeout(() => {
            minTimeElapsedRef.current = true;
            loadingTimeoutRef.current = null;
            // If audios are already ready, unlock
            if (audiosReady) {
                setButtonsLocked(false);
            }
        }, 1250);
    };

    // Monitor when both audios are ready to play
    useEffect(() => {
        const leftEl = audioLeftRef.current;
        const rightEl = audioRightRef.current;

        if (!leftEl || !rightEl || !left || !right) {
            setAudiosReady(false);
            return;
        }

        let leftReady = false;
        let rightReady = false;

        const checkBothReady = () => {
            if (leftReady && rightReady) {
                setAudiosReady(true);
                // Only unlock if cooldown has passed
                if (minTimeElapsedRef.current) {
                    setButtonsLocked(false);
                }
            }
        };

        const onLeftCanPlay = () => {
            leftReady = true;
            checkBothReady();
        };

        const onRightCanPlay = () => {
            rightReady = true;
            checkBothReady();
        };

        // Check current ready state
        if (leftEl.readyState >= 2) {
            leftReady = true;
        } else {
            leftEl.addEventListener('canplay', onLeftCanPlay, { once: true });
        }

        if (rightEl.readyState >= 2) {
            rightReady = true;
        } else {
            rightEl.addEventListener('canplay', onRightCanPlay, { once: true });
        }

        checkBothReady();

        return () => {
            leftEl.removeEventListener('canplay', onLeftCanPlay);
            rightEl.removeEventListener('canplay', onRightCanPlay);
        };
    }, [left, right]);

    // Clean up timeout on unmount
    useEffect(() => {
        return () => {
            if (loadingTimeoutRef.current) {
                clearTimeout(loadingTimeoutRef.current);
            }
        };
    }, []);

    // Save current playback time for continuity
    const captureCurrentTime = () => {

        const leftAudio = audioLeftRef.current;
        const rightAudio = audioRightRef.current;
        if (!leftAudio || !rightAudio) return;
        sharedTimeRef.current = Math.max(leftAudio.currentTime, rightAudio.currentTime);

    };

    const loadPair = (dataFromQuery: any) => {

        if (!dataFromQuery) return;

        // Store current playback time so the previous comparison resumes seamlessly
        captureCurrentTime();

        // Resolve server URLs → cached blob URLs (or original if not cached yet)
        const resolvedLeft = resolveUrl(dataFromQuery.leftAudioUrl ?? "");
        const resolvedRight = resolveUrl(dataFromQuery.rightAudioUrl ?? "");

        // SEAMLESS TRANSITION LOGIC (eliminates jarring pause on NEXT)
        // The preload elements were already fully buffered in the previous step.
        // When the new pair matches exactly what was preloaded, we swap the DOM
        // references so the pre-buffered audio becomes the active player.
        const isSeamlessSwitch =
            internalNavigationRef.current &&
            preloadLeftRef.current &&
            preloadRightRef.current &&
            preloadLeftRef.current.src &&
            preloadLeftRef.current.src === resolvedLeft &&
            preloadRightRef.current.src === resolvedRight;

        if (isSeamlessSwitch) {
            const leftAudio = audioLeftRef.current;
            const rightAudio = audioRightRef.current;
            if (leftAudio) leftAudio.pause();
            if (rightAudio) rightAudio.pause();

            // Swap: preloaded (already ready) becomes the active player
            [audioLeftRef.current, preloadLeftRef.current] = [preloadLeftRef.current, audioLeftRef.current];
            [audioRightRef.current, preloadRightRef.current] = [preloadRightRef.current, audioRightRef.current];

            seamlessRef.current = true;
            // For seamless transitions, audios are already ready
            setAudiosReady(true);
            setButtonsLocked(false);
            // Mark cooldown as passed so it doesn't block
            minTimeElapsedRef.current = true;
        }

        // Preload the pair AFTER the current one (using the swapped preload slot)
        if (dataFromQuery.hasNext && preloadLeftRef.current && preloadRightRef.current) {
            if (dataFromQuery.nextLeftUrl) {
                preloadLeftRef.current.src = resolveUrl(dataFromQuery.nextLeftUrl);
                preloadLeftRef.current.load();
            }
            if (dataFromQuery.nextRightUrl) {
                preloadRightRef.current.src = resolveUrl(dataFromQuery.nextRightUrl);
                preloadRightRef.current.load();
            }
        }
        setLeft(resolvedLeft);
        setRight(resolvedRight);
        setCurrentIteration(dataFromQuery.currentIteration);


        // If page just loaded, do not auto-select
        if (internalNavigationRef.current) {
            // Auto-select left when navigating between comparisons (next/goBack)
            setSelected("left");
        } else if (isFirstLoadRef.current) {
            // Initial load: no selection
            setSelected(null);
            isFirstLoadRef.current = false;
        } else {
            setSelected(null);
        }

        internalNavigationRef.current = false;

    };

    // Query for getting comparison data with React Query
    const { data, isLoading: isQueryLoading, refetch } = useQuery({
        queryKey: ["comparison", numSurveyId, userId],
        queryFn: () => getNextComparison(numSurveyId, userId),
        enabled: false, // Disable automatic fetching
        retry: false,
    });

    // Effect to load data when query data changes
    useEffect(() => {
        if (data) {
            loadPair(data);
        }
    }, [data]);

    // Initial load
    useEffect(() => {
        refetch();
    }, [userId, surveyId]);

    const goBackMutation = useMutation({
        mutationFn: () => goBack(numSurveyId, userId!),
        retry: false,
        onSuccess: async () => {
            internalNavigationRef.current = true;
            await refetch();
        },
        onError: () => {
            setButtonsLocked(false);
        },
    });

    // Logic to go to previous iteration
    const handleGoBack = async () => {

        // First iteration has no "previous" -> ignore back navigation
        if (currentIteration <= 1) return;
        lockButtons();
        await goBackMutation.mutateAsync();
    };

    // Listen to browser back buttons and trigger goBack logic (only if not on the first iteration, otherwise we let the browser handle it normally)
    useEffect(() => {
        const handlePopState = () => {
            if (currentIteration > 1) {
                handleGoBack();
            }
        };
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
        if (left) leftEl.load();
        if (right) rightEl.load();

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
        if (leftEl.readyState >= 2 && rightEl.readyState >= 2)
            onCanPlay();
    }, [left, right, selected]);

    // Handle mute / play logic when selection changes
    useEffect(() => {
        const leftAudio = audioLeftRef.current;
        const rightAudio = audioRightRef.current;
        if (!leftAudio || !rightAudio) return;

        if (!selected) {
            leftAudio.volume = 0;
            rightAudio.volume = 0;
            return;
        }

        if (leftAudio.paused) leftAudio.play().catch(() => { });
        if (rightAudio.paused) rightAudio.play().catch(() => { });

        // Adjust volume depending on user selection (fade out the unselected one)
        leftAudio.volume = selected === "left" ? 1.0 : 0.0;
        rightAudio.volume = selected === "right" ? 1.0 : 0.0;
    }, [selected]);

    // useEffect to constantly keep sharedTimeRef updated
    useEffect(() => {
        const leftAudio = audioLeftRef.current;
        const rightAudio = audioRightRef.current;

        if (!leftAudio || !rightAudio) return;

        const updateSharedTime = () => {
            // Update with the time of the audio that is currently playing (volume > 0)
            if (leftAudio.volume > 0 && !leftAudio.paused) {
                sharedTimeRef.current = leftAudio.currentTime;
            } else if (rightAudio.volume > 0 && !rightAudio.paused) {
                sharedTimeRef.current = rightAudio.currentTime;
            } else if (selected === "left") {
                sharedTimeRef.current = leftAudio.currentTime;
            } else if (selected === "right") {
                sharedTimeRef.current = rightAudio.currentTime;
            }
        };

        const interval = setInterval(updateSharedTime, 100);

        return () => clearInterval(interval);
    }, [selected]);

    // Mark initial load as complete only once both audios are ready
    useEffect(() => {
        if (left && right && audiosReady && !initialLoadComplete) {
            setInitialLoadComplete(true);
        }
    }, [left, right, audiosReady, initialLoadComplete]);


    const handleSelect = (side: "left" | "right") => {

        const leftAudio = audioLeftRef.current;
        const rightAudio = audioRightRef.current;

        const currentTime = sharedTimeRef.current;
        if (side === "left" && Math.abs(leftAudio.currentTime - currentTime) > 0.1) {
            leftAudio.currentTime = currentTime;
        } else if (side === "right" && Math.abs(rightAudio.currentTime - currentTime) > 0.1) {
            rightAudio.currentTime = currentTime;
        }

        if (leftAudio.paused) {
            leftAudio.play().catch(() => { });
        }
        if (rightAudio.paused) {
            rightAudio.play().catch(() => { });
        }

        if (side === "left") {
            leftAudio.volume = 1;
            rightAudio.volume = 0;
        } else {
            rightAudio.volume = 1;
            leftAudio.volume = 0;
        }

        setSelected(side);
    };

    const recordChoiceMutation = useMutation({
        mutationFn: (payload: { preferRight: boolean }) =>
            recordChoice(numSurveyId, userId!, payload),
        retry: false,
        onSuccess: async (result) => {
            if (result === true) {
                navigate(ROUTES.MAIN_MENU);
            } else {
                internalNavigationRef.current = true;
                await refetch();
            }
        },
        onError: () => {
            setButtonsLocked(false);
        },
    });

    const handleNext = async () => {
        if (!selected || !left || !right) return;
        lockButtons();
        await recordChoiceMutation.mutateAsync({

            preferRight: selected === "right",
        });
    };

    const cancelMutation = useMutation({
        mutationFn: () => cancelSurveyProgress(numSurveyId, userId!),
        retry: false,
        onSuccess: () => {
            navigate(ROUTES.MAIN_MENU);
        },
        onError: () => {
            setButtonsLocked(false);
        },
    });

    const handleCancel = async () => {
        if (!window.confirm(t.cancelSurveyConfirm)) return;
        lockButtons();
        await cancelMutation.mutateAsync();
    };

    const handleStopAndMute = () => {
        // Save current time before stopping
        const leftAudio = audioLeftRef.current;
        const rightAudio = audioRightRef.current;
        if (leftAudio && rightAudio) {
            sharedTimeRef.current = Math.max(leftAudio.currentTime, rightAudio.currentTime);
        }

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

    //  Dynamic button order based on single vs multi column layout 
    const buttonContainerRef = useRef<HTMLDivElement>(null);
    const [isSingleColumn, setIsSingleColumn] = useState(false);

    useEffect(() => {
        const container = buttonContainerRef.current;
        if (!container) return;

        const checkColumnLayout = () => {
            // Get all direct button children (the buttons inside the container)
            const buttons = Array.from(container.children) as HTMLElement[];
            if (buttons.length < 2) return;

            const firstTop = buttons[0].getBoundingClientRect().top;
            const secondTop = buttons[1].getBoundingClientRect().top;
            // If the second button is not on the same row (top differs significantly), it's single column.
            const single = Math.abs(secondTop - firstTop) > 5; // tolerance for subpixel differences
            setIsSingleColumn(single);
        };

        // Initial check after layout
        const rafId = requestAnimationFrame(checkColumnLayout);
        // Observe resize of the container
        const resizeObserver = new ResizeObserver(() => {
            requestAnimationFrame(checkColumnLayout);
        });
        resizeObserver.observe(container);

        return () => {
            cancelAnimationFrame(rafId);
            resizeObserver.disconnect();
        };
    }, [left, right]); // re-run when content changes (e.g., after next/back)

    // Show loading until first comparison's audio elements are fully ready
    if (!initialLoadComplete) {
        return (
            <div className="container">
                <div className="card relative">
                    {/* Audio elements are always rendered so they can load in background */}
                    <audio ref={preloadLeftRef} preload="auto" style={{ display: "none" }} />
                    <audio ref={preloadRightRef} preload="auto" style={{ display: "none" }} />
                    <audio ref={audioLeftRef} loop style={{ display: "none" }} />
                    <audio ref={audioRightRef} loop style={{ display: "none" }} />
                    <div className="transition-opacity duration-200">
                        <div>{t.loading}</div>
                    </div>
                </div>
            </div>
        );
    }

    const isInputDisabled = buttonsLocked || recordChoiceMutation.isLoading || !audiosReady || goBackMutation.isLoading || cancelMutation.isLoading || isQueryLoading;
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

    // Define button metadata
    const prevButton = {
        key: "prev",
        label: t.previousComparison,
        onClick: handleGoBack,
        disabled: currentIteration <= 1 || isInputDisabled,
        className: "btn px-2.5 py-1",
        style: actionButtonStyle(currentIteration <= 1 || isInputDisabled),
    };

    const nextButton = {
        key: "next",
        label: t.nextComparison,
        onClick: handleNext,
        disabled: !selected || isInputDisabled,
        className: "btn px-2.5 py-1",
        style: actionButtonStyle(!selected || isInputDisabled),
    };

    const stopButton = {
        key: "stop",
        label: t.stopAndMute,
        onClick: handleStopAndMute,
        disabled: !selected || isInputDisabled,
        className: "yellowbtn px-2.5 py-1",
        style: actionButtonStyle(!selected || isInputDisabled),
    };

    const cancelButton = {
        key: "cancel",
        label: t.cancelSurvey,
        onClick: handleCancel,
        disabled: isInputDisabled,
        className: "redbtn px-2.5 py-1",
        style: actionButtonStyle(isInputDisabled),
    };

    // Order depends on layout: single column -> [next, prev, stop, cancel]; multi column -> [prev, next, stop, cancel]
    const getOrderedButtons = () => {
        if (isSingleColumn) {
            return [nextButton, prevButton, stopButton, cancelButton];
        } else {
            return [prevButton, nextButton, stopButton, cancelButton];
        }
    };

    return (
        <div className="container">
            <div className="card relative">
                <div className="transition-opacity duration-200">

                    <h2 className="title">
                        {t.surveyComparisonTitle}
                    </h2>
                    <p style={{ fontSize: "16px", marginBottom: "8px", color: "#555", textAlign: "justify", hyphens: "auto" }}>
                        {t.selectionInstruction}
                    </p>
                    <p style={{ fontSize: "20px", marginBottom: "24px", marginTop: "20px" }}>
                        {`${t.iteration} ${currentIteration}`}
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
                        ref={buttonContainerRef}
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
                        {getOrderedButtons().map((btn) => (
                            <button
                                key={btn.key}
                                onClick={btn.onClick}
                                disabled={btn.disabled}
                                className={btn.className}
                                style={btn.style}
                            >
                                {btn.label}
                            </button>
                        ))}
                    </div>
                </div>
            </div>
        </div>
    );
}