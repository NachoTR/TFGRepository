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

    // Web Audio API
    const audioCtxRef = useRef<AudioContext | null>(null);
    const leftGainRef = useRef<GainNode | null>(null);
    const rightGainRef = useRef<GainNode | null>(null);
    const leftSourceRef = useRef<AudioBufferSourceNode | null>(null);
    const rightSourceRef = useRef<AudioBufferSourceNode | null>(null);

    // Buffer cache
    const bufferCacheRef = useRef<Map<string, AudioBuffer>>(new Map());

    const internalNavigationRef = useRef(false);
    const isFirstLoadRef = useRef(true);

    // Shared playback position (seconds)
    const sharedTimeRef = useRef<number>(0);

    const selectedRef = useRef<"left" | "right" | null>(null);

    // Overlay
    const [showOverlay, setShowOverlay] = useState(false);
    const showOverlayRef = useRef(false);
    const [overlayMinTimeElapsed, setOverlayMinTimeElapsed] = useState(true);
    const overlayTimeoutRef = useRef<NodeJS.Timeout | null>(null);

    // Audio cache (blob URLs)
    const audioCacheRef = useRef<Map<string, string>>(new Map());

    const [initialLoadComplete, setInitialLoadComplete] = useState(false);

    const resolveUrl = (url: string): string =>
        audioCacheRef.current.get(url) ?? url;

    const [audiosReady, setAudiosReady] = useState(false);
    const loadingNewAudioRef = useRef(false);

    // Pending data
    const pendingLeftUrlRef = useRef<string | null>(null);
    const pendingRightUrlRef = useRef<string | null>(null);
    const pendingIterationRef = useRef<number | null>(null);
    const pendingNextLeftUrlRef = useRef<string | null>(null);
    const pendingNextRightUrlRef = useRef<string | null>(null);
    const pendingHasNextRef = useRef<boolean>(false);
    const pendingInternalNavRef = useRef<boolean>(false);
    const [pendingAudioReady, setPendingAudioReady] = useState(false);
    const pendingAudioReadyRef = useRef(false);

    const pausedRef = useRef(false);

    // Detect Firefox
    const isFirefox = typeof InstallTrigger !== 'undefined';

    // Load and decode audio buffer
    const loadBuffer = async (url: string): Promise<AudioBuffer> => {
        if (bufferCacheRef.current.has(url)) {
            return bufferCacheRef.current.get(url)!;
        }
        const response = await fetch(url);
        const arrayBuffer = await response.arrayBuffer();
        const audioBuffer = await audioCtxRef.current!.decodeAudioData(arrayBuffer);
        bufferCacheRef.current.set(url, audioBuffer);
        return audioBuffer;
    };

    // Start playing buffers from specific offset
    const startBuffers = (leftBuffer: AudioBuffer, rightBuffer: AudioBuffer, offset: number) => {
        const ctx = audioCtxRef.current;
        if (!ctx) return;

        // Stop existing sources
        if (leftSourceRef.current) {
            try { leftSourceRef.current.stop(); } catch (e) { }
        }
        if (rightSourceRef.current) {
            try { rightSourceRef.current.stop(); } catch (e) { }
        }

        // Create new sources
        const leftSource = ctx.createBufferSource();
        const rightSource = ctx.createBufferSource();
        leftSource.buffer = leftBuffer;
        rightSource.buffer = rightBuffer;
        leftSource.loop = true;
        rightSource.loop = true;

        leftSource.connect(leftGainRef.current!);
        rightSource.connect(rightGainRef.current!);

        // For Firefox, use a slightly delayed start to ensure sync
        const startTime = ctx.currentTime + 0.01;
        const safeOffset = Math.max(0, Math.min(offset, leftBuffer.duration - 0.1));

        leftSource.start(startTime, safeOffset);
        rightSource.start(startTime, safeOffset);

        leftSourceRef.current = leftSource;
        rightSourceRef.current = rightSource;

        // Store the start time and offset for time tracking
        (leftSource as any)._startTime = startTime;
        (leftSource as any)._startOffset = safeOffset;
        (rightSource as any)._startTime = startTime;
        (rightSource as any)._startOffset = safeOffset;
    };

    // Get current playback position
    const getCurrentPosition = (): number => {
        const ctx = audioCtxRef.current;
        if (!ctx) return sharedTimeRef.current;

        // Get the active source
        const activeSource = selectedRef.current === "left" ? leftSourceRef.current : rightSourceRef.current;
        if (activeSource && (activeSource as any)._startTime && activeSource.buffer) {
            const elapsed = ctx.currentTime - (activeSource as any)._startTime;
            const offset = (activeSource as any)._startOffset || 0;
            const position = (offset + elapsed) % activeSource.buffer.duration;
            return position;
        }

        return sharedTimeRef.current;
    };

    useEffect(() => {
        selectedRef.current = selected;
    }, [selected]);

    // Pre-fetch and decode all audio files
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
                            // ignore
                        }
                    })
                );
            } catch {
                // ignore
            }
        };

        audioCacheRef.current.forEach((blobUrl) => URL.revokeObjectURL(blobUrl));
        audioCacheRef.current = new Map();
        bufferCacheRef.current.clear();

        prefetchAudios();

        return () => {
            cancelled = true;
            localBlobUrls.forEach((u) => URL.revokeObjectURL(u));
            audioCacheRef.current = new Map();
            bufferCacheRef.current.clear();
        };
    }, [surveyId]);

    if (!surveyId) {
        return <div className="container">{t.loading}</div>;
    }

    const numSurveyId = Number(surveyId);

    const lockButtons = () => {
        setButtonsLocked(true);
        setAudiosReady(false);
        loadingNewAudioRef.current = true;

        showOverlayRef.current = true;
        setShowOverlay(true);
        setOverlayMinTimeElapsed(false);
        if (overlayTimeoutRef.current) {
            clearTimeout(overlayTimeoutRef.current);
        }
        overlayTimeoutRef.current = setTimeout(() => {
            overlayTimeoutRef.current = null;
            setOverlayMinTimeElapsed(true);
        }, 650);
    };

    useEffect(() => {
        if (loadingNewAudioRef.current) return;
        setAudiosReady(true);
        setButtonsLocked(false);
    }, [left, right]);

    // Hide overlay and commit pending iteration
    useEffect(() => {
        if (showOverlay && overlayMinTimeElapsed && pendingAudioReady) {
            if (pendingLeftUrlRef.current && pendingRightUrlRef.current && pendingIterationRef.current !== null) {
                const applyNewIteration = async () => {
                    // Get current position before changing
                    const currentPos = getCurrentPosition();

                    const leftBuffer = await loadBuffer(pendingLeftUrlRef.current!);
                    const rightBuffer = await loadBuffer(pendingRightUrlRef.current!);

                    // Start new buffers at the saved position
                    startBuffers(leftBuffer, rightBuffer, currentPos);

                    pausedRef.current = false;

                    // Set gains (left preselected)
                    const ctx = audioCtxRef.current;
                    if (ctx) {
                        leftGainRef.current!.gain.setValueAtTime(1.0, ctx.currentTime);
                        rightGainRef.current!.gain.setValueAtTime(0.0, ctx.currentTime);
                    }

                    // Hide overlay
                    showOverlayRef.current = false;
                    setShowOverlay(false);

                    // Update state
                    setLeft(pendingLeftUrlRef.current);
                    setRight(pendingRightUrlRef.current);
                    setCurrentIteration(pendingIterationRef.current);
                    setSelected("left");
                    sharedTimeRef.current = currentPos;

                    // Clear pending
                    pendingLeftUrlRef.current = null;
                    pendingRightUrlRef.current = null;
                    pendingIterationRef.current = null;
                    pendingNextLeftUrlRef.current = null;
                    pendingNextRightUrlRef.current = null;
                    pendingHasNextRef.current = false;
                    pendingInternalNavRef.current = false;
                    setPendingAudioReady(false);
                    pendingAudioReadyRef.current = false;

                    loadingNewAudioRef.current = false;
                    setAudiosReady(true);
                    setButtonsLocked(false);
                };

                applyNewIteration();
            }
        }
    }, [showOverlay, overlayMinTimeElapsed, pendingAudioReady]);

    useEffect(() => {
        return () => {
            if (overlayTimeoutRef.current) {
                clearTimeout(overlayTimeoutRef.current);
            }
        };
    }, []);

    // Initialize Web Audio API
    useEffect(() => {
        const ctx = new AudioContext();
        audioCtxRef.current = ctx;

        const leftGain = ctx.createGain();
        const rightGain = ctx.createGain();
        leftGain.gain.value = 0;
        rightGain.gain.value = 0;
        leftGain.connect(ctx.destination);
        rightGain.connect(ctx.destination);

        leftGainRef.current = leftGain;
        rightGainRef.current = rightGain;

        return () => {
            ctx.close();
        };
    }, []);

    // Start playback when user selects a side for the first time
    useEffect(() => {
        if (!initialLoadComplete) return;
        if (!selected) return;
        if (!left || !right) return;

        // Check if buffers are already loaded and no sources are playing
        const leftBuffer = bufferCacheRef.current.get(left);
        const rightBuffer = bufferCacheRef.current.get(right);

        if (leftBuffer && rightBuffer && !leftSourceRef.current && !rightSourceRef.current) {
            // Start playback from beginning (offset 0)
            const ctx = audioCtxRef.current;
            if (!ctx) return;

            const leftSource = ctx.createBufferSource();
            const rightSource = ctx.createBufferSource();
            leftSource.buffer = leftBuffer;
            rightSource.buffer = rightBuffer;
            leftSource.loop = true;
            rightSource.loop = true;

            leftSource.connect(leftGainRef.current!);
            rightSource.connect(rightGainRef.current!);

            // Set gains based on selected side
            leftGainRef.current!.gain.setValueAtTime(selected === "left" ? 1.0 : 0.0, ctx.currentTime);
            rightGainRef.current!.gain.setValueAtTime(selected === "right" ? 1.0 : 0.0, ctx.currentTime);

            const startTime = ctx.currentTime + 0.01;

            // Resume from paused position OR start from beginning
            const offset = pausedRef.current
                ? sharedTimeRef.current
                : 0;

            // Prevent invalid offsets near buffer end
            const safeOffset = Math.max(
                0,
                Math.min(offset, leftBuffer.duration - 0.1)
            );

            leftSource.start(startTime, safeOffset);
            rightSource.start(startTime, safeOffset);

            leftSourceRef.current = leftSource;
            rightSourceRef.current = rightSource;

            (leftSource as any)._startTime = startTime;
            (leftSource as any)._startOffset = safeOffset;
            (rightSource as any)._startTime = startTime;
            (rightSource as any)._startOffset = safeOffset;

            // Playback has resumed
            pausedRef.current = false;
        }
    }, [initialLoadComplete, selected, left, right]);

    const preparePendingAudio = async (leftUrl: string, rightUrl: string) => {
        await Promise.all([
            loadBuffer(leftUrl),
            loadBuffer(rightUrl)
        ]);

        if (!pendingAudioReadyRef.current) {
            pendingAudioReadyRef.current = true;
            setPendingAudioReady(true);
        }
    };

    const loadPair = async (dataFromQuery: any) => {
        if (!dataFromQuery) return;

        const resolvedLeft = resolveUrl(dataFromQuery.leftAudioUrl ?? "");
        const resolvedRight = resolveUrl(dataFromQuery.rightAudioUrl ?? "");
        const nextLeft = dataFromQuery.hasNext ? resolveUrl(dataFromQuery.nextLeftUrl ?? "") : null;
        const nextRight = dataFromQuery.hasNext ? resolveUrl(dataFromQuery.nextRightUrl ?? "") : null;

        if (!internalNavigationRef.current && isFirstLoadRef.current) {
            // Initial load - load buffers but don't start playback yet
            const leftBuffer = await loadBuffer(resolvedLeft);
            const rightBuffer = await loadBuffer(resolvedRight);

            // Store buffers for later use without starting playback
            bufferCacheRef.current.set(resolvedLeft, leftBuffer);
            bufferCacheRef.current.set(resolvedRight, rightBuffer);

            setLeft(resolvedLeft);
            setRight(resolvedRight);
            setCurrentIteration(dataFromQuery.currentIteration);
            setSelected(null);
            isFirstLoadRef.current = false;

            setInitialLoadComplete(true);
            setAudiosReady(true);
            return;
        }

        pendingLeftUrlRef.current = resolvedLeft;
        pendingRightUrlRef.current = resolvedRight;
        pendingIterationRef.current = dataFromQuery.currentIteration;
        pendingNextLeftUrlRef.current = nextLeft;
        pendingNextRightUrlRef.current = nextRight;
        pendingHasNextRef.current = dataFromQuery.hasNext;
        pendingInternalNavRef.current = internalNavigationRef.current;

        preparePendingAudio(resolvedLeft, resolvedRight);
    };

    const { data, isLoading: isQueryLoading, refetch } = useQuery({
        queryKey: ["comparison", numSurveyId, userId],
        queryFn: () => getNextComparison(numSurveyId, userId),
        enabled: false,
        retry: false,
    });

    useEffect(() => {
        if (data) {
            loadPair(data);
        }
    }, [data]);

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

    const handleGoBack = async () => {
        if (currentIteration <= 1) return;
        lockButtons();
        await goBackMutation.mutateAsync();
    };

    useEffect(() => {
        const handlePopState = () => {
            if (currentIteration > 1) {
                handleGoBack();
            }
        };
        window.addEventListener("popstate", handlePopState);
        return () => window.removeEventListener("popstate", handlePopState);
    }, [currentIteration]);

    useEffect(() => {
        const handleBeforeUnload = () => {
            if (left) localStorage.removeItem(`audioTime_${left}`);
            if (right) localStorage.removeItem(`audioTime_${right}`);
        };
        window.addEventListener("beforeunload", handleBeforeUnload);
        return () => window.removeEventListener("beforeunload", handleBeforeUnload);
    }, [left, right]);

    // Track current position continuously
    useEffect(() => {
        if (!initialLoadComplete) return;

        const interval = setInterval(() => {
            if (showOverlayRef.current) return;
            sharedTimeRef.current = getCurrentPosition();
        }, 50);

        return () => clearInterval(interval);
    }, [initialLoadComplete]);

    // Handle selection change (instant gain change)
    const handleSelect = (side: "left" | "right") => {
        audioCtxRef.current?.resume();

        const ctx = audioCtxRef.current;
        if (!ctx || !leftGainRef.current || !rightGainRef.current) return;

        const now = ctx.currentTime;
        leftGainRef.current.gain.setValueAtTime(side === "left" ? 1.0 : 0.0, now);
        rightGainRef.current.gain.setValueAtTime(side === "right" ? 1.0 : 0.0, now);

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

    const stopSource = (source: AudioBufferSourceNode | null) => {
        if (!source) return;

        try {
            source.stop();
        } catch {
            // ignore
        }

        try {
            source.disconnect();
        } catch {
            // ignore
        }
    };

    const handleStopAndMute = () => {
        const ctx = audioCtxRef.current;
        if (!ctx) return;

        // Save current synchronized playback position
        sharedTimeRef.current = getCurrentPosition();

        // Mark playback as paused
        pausedRef.current = true;

        // Mute immediately
        const now = ctx.currentTime;

        if (leftGainRef.current && rightGainRef.current) {
            leftGainRef.current.gain.setValueAtTime(0, now);
            rightGainRef.current.gain.setValueAtTime(0, now);
        }

        // Stop BOTH synchronized sources
        stopSource(leftSourceRef.current);
        stopSource(rightSourceRef.current);

        // Clear refs so playback can later be recreated
        leftSourceRef.current = null;
        rightSourceRef.current = null;

        setSelected(null);
    };

    // Dynamic button order
    const buttonContainerRef = useRef<HTMLDivElement>(null);
    const [isSingleColumn, setIsSingleColumn] = useState(false);

    const updateColumnLayout = () => {
        const container = buttonContainerRef.current;
        if (!container) return;

        const buttons = Array.from(container.children) as HTMLElement[];
        if (buttons.length < 2) return;

        const firstRect = buttons[0].getBoundingClientRect();
        const secondRect = buttons[1].getBoundingClientRect();

        const single = Math.abs(secondRect.top - firstRect.top) > 5;
        setIsSingleColumn(single);
    };

    useEffect(() => {
        const timer = setTimeout(() => {
            updateColumnLayout();
        }, 100);

        const container = buttonContainerRef.current;
        let resizeObserver: ResizeObserver | null = null;

        if (container) {
            resizeObserver = new ResizeObserver(() => {
                updateColumnLayout();
            });
            resizeObserver.observe(container);
        }

        window.addEventListener('resize', updateColumnLayout);

        return () => {
            clearTimeout(timer);
            if (resizeObserver) {
                resizeObserver.disconnect();
            }
            window.removeEventListener('resize', updateColumnLayout);
        };
    }, [left, right, initialLoadComplete]);

    useEffect(() => {
        if (initialLoadComplete) {
            const timer = setTimeout(() => {
                updateColumnLayout();
            }, 100);
            return () => clearTimeout(timer);
        }
    }, [initialLoadComplete]);

    const isInputDisabled = buttonsLocked || recordChoiceMutation.isLoading || !audiosReady || goBackMutation.isLoading || cancelMutation.isLoading || isQueryLoading || showOverlay;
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

    const getOrderedButtons = () => {
        if (isSingleColumn) {
            return [nextButton, prevButton, stopButton, cancelButton];
        } else {
            return [prevButton, nextButton, stopButton, cancelButton];
        }
    };

    return (
        <div className="container">
            {!initialLoadComplete ? (
                <div>{t.loading}</div>
            ) : (
                <div className="card" style={{ position: "relative" }}>
                    {showOverlay && (
                        <div style={{
                            position: "absolute",
                            top: 0,
                            left: 0,
                            right: 0,
                            bottom: 0,
                            display: "flex",
                            alignItems: "center",
                            justifyContent: "center",
                            zIndex: 10,
                            borderRadius: "inherit",
                        }}>
                            <span style={{ fontSize: "20px" }}>{t.loading}</span>
                        </div>
                    )}
                    <div className="transition-opacity duration-200" style={{ opacity: showOverlay ? 0.4 : 1 }}>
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
                            <div style={{ display: "flex", flexDirection: "column", alignItems: "center" }}>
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
            )}
        </div>
    );
}