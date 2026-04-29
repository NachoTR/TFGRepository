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

    // Overlay state and refs: showOverlay controls visibility, showOverlayRef mirrors it
    // for use inside async callbacks; overlayMinTimeElapsed tracks the 650ms minimum delay
    const [showOverlay, setShowOverlay] = useState(false);
    const showOverlayRef = useRef(false);
    const [overlayMinTimeElapsed, setOverlayMinTimeElapsed] = useState(true);
    const overlayTimeoutRef = useRef<NodeJS.Timeout | null>(null);

    // Map from server URL → blob object URL. Built once per page mount.
    const audioCacheRef = useRef<Map<string, string>>(new Map());

    const [initialLoadComplete, setInitialLoadComplete] = useState(false);

    // Resolve a server URL to its cached blob URL.
    const resolveUrl = (url: string): string =>
        audioCacheRef.current.get(url) ?? url;

    const [audiosReady, setAudiosReady] = useState(false);

    // When true the readiness monitor defers to the source-loading effect,
    // which manages audiosReady/buttonsLocked directly during user navigation.
    const loadingNewAudioRef = useRef(false);

    // Pending data for the next iteration (applied only after overlay closes)
    const pendingLeftUrlRef = useRef<string | null>(null);
    const pendingRightUrlRef = useRef<string | null>(null);
    const pendingIterationRef = useRef<number | null>(null);
    const pendingNextLeftUrlRef = useRef<string | null>(null);
    const pendingNextRightUrlRef = useRef<string | null>(null);
    const pendingHasNextRef = useRef<boolean>(false);
    const pendingInternalNavRef = useRef<boolean>(false);
    const [pendingAudioReady, setPendingAudioReady] = useState(false);
    const pendingAudioReadyRef = useRef(false);

    // Pre-fetch all 4 audio files as blobs on mount.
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
        return <div className="container">{t.loading}</div>;
    }

    const numSurveyId = Number(surveyId);

    // Lock buttons and show overlay with 650ms minimum delay (navigation only)
    const lockButtons = () => {
        setButtonsLocked(true);
        setAudiosReady(false);
        // Signal the readiness monitor to skip; the source-loading effect takes over
        loadingNewAudioRef.current = true;

        // Show transition overlay for at least 650ms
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

    // Monitor when both audios are ready to play (for regular cases, not during navigation)
    useEffect(() => {
        // During navigation the source-loading effect manages readiness directly
        if (loadingNewAudioRef.current) return;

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
                // No cooldown – unlock as soon as audios are ready
                setButtonsLocked(false);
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

    // Hide overlay once both the 650ms minimum delay and pending audio readiness are met
    // When hiding, we commit the pending data (swap audio, update iteration number)
    useEffect(() => {
        if (showOverlay && overlayMinTimeElapsed && pendingAudioReady) {
            // Commit the pending iteration: swap audio elements and update UI
            if (pendingLeftUrlRef.current && pendingRightUrlRef.current && pendingIterationRef.current !== null) {
                // Prepare seamless flag to avoid reload in the audio source effect
                seamlessRef.current = true;

                const leftActive = audioLeftRef.current;
                const rightActive = audioRightRef.current;
                const leftPreload = preloadLeftRef.current;
                const rightPreload = preloadRightRef.current;

                if (leftActive && rightActive && leftPreload && rightPreload) {
                    // Pause old active audio (now becomes preload slot)
                    leftActive.pause();
                    rightActive.pause();
                    // Set volume of old active to 0
                    leftActive.volume = 0;
                    rightActive.volume = 0;
                    // Swap refs: preloaded (new) becomes active
                    audioLeftRef.current = leftPreload;
                    audioRightRef.current = rightPreload;
                    preloadLeftRef.current = leftActive;
                    preloadRightRef.current = rightActive;

                    // Sync time and start playback of new active audio
                    const time = sharedTimeRef.current ?? 0;
                    audioLeftRef.current.currentTime = time;
                    // Do NOT set right audio currentTime here (prevents timestamp mismatch)
                    // audioRightRef.current.currentTime = time;   // removed

                    audioLeftRef.current.loop = true;
                    audioRightRef.current.loop = true;
                    audioLeftRef.current.volume = selected === "left" ? 1.0 : 0.0;
                    audioRightRef.current.volume = selected === "right" ? 1.0 : 0.0;

                    if (selected !== null && !showOverlay) {
                        if (audioLeftRef.current.paused) audioLeftRef.current.play().catch(() => { });
                        if (audioRightRef.current.paused) audioRightRef.current.play().catch(() => { });
                    }

                    // Load the next-next pair into the freed preload slots (old active)
                    if (pendingHasNextRef.current && pendingNextLeftUrlRef.current && preloadLeftRef.current) {
                        preloadLeftRef.current.src = pendingNextLeftUrlRef.current;
                        preloadLeftRef.current.load();
                    }
                    if (pendingHasNextRef.current && pendingNextRightUrlRef.current && preloadRightRef.current) {
                        preloadRightRef.current.src = pendingNextRightUrlRef.current;
                        preloadRightRef.current.load();
                    }
                }

                // Update state variables to reflect new comparison
                setLeft(pendingLeftUrlRef.current);
                setRight(pendingRightUrlRef.current);
                setCurrentIteration(pendingIterationRef.current);
                if (pendingInternalNavRef.current) {
                    setSelected("left");
                }

                // Clear pending data
                pendingLeftUrlRef.current = null;
                pendingRightUrlRef.current = null;
                pendingIterationRef.current = null;
                pendingNextLeftUrlRef.current = null;
                pendingNextRightUrlRef.current = null;
                pendingHasNextRef.current = false;
                pendingInternalNavRef.current = false;
                setPendingAudioReady(false);
                pendingAudioReadyRef.current = false;
            }

            // After commit, we can unlock buttons and mark audios as ready
            loadingNewAudioRef.current = false;
            setAudiosReady(true);
            setButtonsLocked(false);

            // Hide overlay
            showOverlayRef.current = false;
            setShowOverlay(false);
        }
    }, [showOverlay, overlayMinTimeElapsed, pendingAudioReady, selected]);

    // Clean up timeouts on unmount
    useEffect(() => {
        return () => {
            if (overlayTimeoutRef.current) {
                clearTimeout(overlayTimeoutRef.current);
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

    // Load audio into preload slots and mark pending audio as ready when both are buffered
    const preparePendingAudio = (leftUrl: string, rightUrl: string) => {
        const preloadLeft = preloadLeftRef.current;
        const preloadRight = preloadRightRef.current;
        if (!preloadLeft || !preloadRight) return;

        preloadLeft.pause();
        preloadRight.pause();

        preloadLeft.src = leftUrl;
        preloadRight.src = rightUrl;
        preloadLeft.load();
        preloadRight.load();

        let leftReady = preloadLeft.readyState >= 2;
        let rightReady = preloadRight.readyState >= 2;

        const onLeftCanPlay = () => {
            leftReady = true;
            if (leftReady && rightReady && !pendingAudioReadyRef.current) {
                pendingAudioReadyRef.current = true;
                setPendingAudioReady(true);
            }
        };
        const onRightCanPlay = () => {
            rightReady = true;
            if (leftReady && rightReady && !pendingAudioReadyRef.current) {
                pendingAudioReadyRef.current = true;
                setPendingAudioReady(true);
            }
        };

        if (!leftReady) preloadLeft.addEventListener("canplay", onLeftCanPlay, { once: true });
        if (!rightReady) preloadRight.addEventListener("canplay", onRightCanPlay, { once: true });

        if (leftReady && rightReady && !pendingAudioReadyRef.current) {
            pendingAudioReadyRef.current = true;
            setPendingAudioReady(true);
        }
    };

    const loadPair = (dataFromQuery: any) => {
        if (!dataFromQuery) return;

        // Store current playback time so the previous comparison resumes seamlessly
        captureCurrentTime();

        // Resolve server URLs → cached blob URLs (or original if not cached yet)
        const resolvedLeft = resolveUrl(dataFromQuery.leftAudioUrl ?? "");
        const resolvedRight = resolveUrl(dataFromQuery.rightAudioUrl ?? "");
        const nextLeft = dataFromQuery.hasNext ? resolveUrl(dataFromQuery.nextLeftUrl ?? "") : null;
        const nextRight = dataFromQuery.hasNext ? resolveUrl(dataFromQuery.nextRightUrl ?? "") : null;

        // ---------- INITIAL LOAD (no navigation) ----------
        if (!internalNavigationRef.current && isFirstLoadRef.current) {
            // Directly set state - no overlay, no pending
            setLeft(resolvedLeft);
            setRight(resolvedRight);
            setCurrentIteration(dataFromQuery.currentIteration);
            setSelected(null);
            isFirstLoadRef.current = false;

            // Preload next pair into preload slots for future navigation
            if (dataFromQuery.hasNext && preloadLeftRef.current && preloadRightRef.current) {
                if (nextLeft) {
                    preloadLeftRef.current.src = nextLeft;
                    preloadLeftRef.current.load();
                }
                if (nextRight) {
                    preloadRightRef.current.src = nextRight;
                    preloadRightRef.current.load();
                }
            }
            return;
        }

        // ---------- NAVIGATION (next / back) ----------
        // Store pending data (will be applied after overlay closes)
        pendingLeftUrlRef.current = resolvedLeft;
        pendingRightUrlRef.current = resolvedRight;
        pendingIterationRef.current = dataFromQuery.currentIteration;
        pendingNextLeftUrlRef.current = nextLeft;
        pendingNextRightUrlRef.current = nextRight;
        pendingHasNextRef.current = dataFromQuery.hasNext;
        pendingInternalNavRef.current = internalNavigationRef.current;

        // Start loading the pending audio into preload slots
        preparePendingAudio(resolvedLeft, resolvedRight);
    };

    // Query for getting comparison data with React Query
    const { data, isLoading: isQueryLoading, refetch } = useQuery({
        queryKey: ["comparison", numSurveyId, userId],
        queryFn: () => getNextComparison(numSurveyId, userId),
        enabled: false,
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

    // Update audio sources when left/right URLs change (for initial load or goBack)
    useEffect(() => {
        const leftEl = audioLeftRef.current;
        const rightEl = audioRightRef.current;
        if (!leftEl || !rightEl || !left || !right) return;

        // SEAMLESS PATH: skip all src/load operations (pre-buffered element already ready)
        if (seamlessRef.current) {
            const time = sharedTimeRef.current ?? 0;
            leftEl.currentTime = time;
            rightEl.currentTime = time;  // RESTORED - crucial for right audio sync

            leftEl.volume = selected === "left" ? 1.0 : 0.0;
            rightEl.volume = selected === "right" ? 1.0 : 0.0;

            if (selected !== null) {
                if (leftEl.paused) leftEl.play().catch(() => { });
                if (rightEl.paused) rightEl.play().catch(() => { });
            }

            seamlessRef.current = false;
            return;
        }

        // PRELOAD-SWAP PATH (goBack)
        if (loadingNewAudioRef.current) {
            const preloadLeft = preloadLeftRef.current;
            const preloadRight = preloadRightRef.current;
            if (!preloadLeft || !preloadRight) return;

            leftEl.volume = selected === "left" ? 1.0 : 0.0;
            rightEl.volume = selected === "right" ? 1.0 : 0.0;

            preloadLeft.pause();
            preloadRight.pause();
            preloadLeft.src = left;
            preloadRight.src = right;
            if (left) preloadLeft.load();
            if (right) preloadRight.load();

            let preloadLeftReady = preloadLeft.readyState >= 2;
            let preloadRightReady = preloadRight.readyState >= 2;

            const doSwap = () => {
                const time = sharedTimeRef.current ?? 0;
                preloadLeft.currentTime = time;
                preloadRight.currentTime = time;  // RESTORED
                preloadLeft.muted = selected !== "left";
                preloadRight.muted = selected !== "right";

                audioLeftRef.current = preloadLeft;
                audioRightRef.current = preloadRight;
                preloadLeftRef.current = leftEl;
                preloadRightRef.current = rightEl;

                preloadLeft.loop = true;
                preloadRight.loop = true;
                leftEl.loop = false;
                rightEl.loop = false;

                leftEl.pause();
                rightEl.pause();
                leftEl.volume = 0;
                rightEl.volume = 0;

                loadingNewAudioRef.current = false;
                setAudiosReady(true);
                setButtonsLocked(false);

                if (selected !== null && !showOverlayRef.current) {
                    audioLeftRef.current.play().catch(() => { });
                    audioRightRef.current.play().catch(() => { });
                }
            };

            const onLeftCanPlay = () => { preloadLeftReady = true; if (preloadRightReady) doSwap(); };
            const onRightCanPlay = () => { preloadRightReady = true; if (preloadLeftReady) doSwap(); };

            if (!preloadLeftReady) preloadLeft.addEventListener("canplay", onLeftCanPlay, { once: true });
            if (!preloadRightReady) preloadRight.addEventListener("canplay", onRightCanPlay, { once: true });

            if (preloadLeftReady && preloadRightReady) doSwap();
            return;
        }

        // ORIGINAL NORMAL PATH (initial load)
        leftEl.pause();
        rightEl.pause();
        leftEl.src = left;
        rightEl.src = right;
        if (left) leftEl.load();
        if (right) rightEl.load();

        leftEl.volume = selected === "left" ? 1.0 : 0.0;
        rightEl.volume = selected === "right" ? 1.0 : 0.0;

        const onCanPlay = () => {
            const time = sharedTimeRef.current ?? 0;
            leftEl.currentTime = time;
            rightEl.currentTime = time;  // RESTORED - crucial for right audio sync
            leftEl.muted = selected !== "left";
            rightEl.muted = selected !== "right";

            if (selected !== null && !showOverlayRef.current) {
                leftEl.play().catch(() => { });
                rightEl.play().catch(() => { });
            }

            leftEl.removeEventListener("canplay", onCanPlay);
            rightEl.removeEventListener("canplay", onCanPlay);
        };

        leftEl.addEventListener("canplay", onCanPlay, { once: true });
        rightEl.addEventListener("canplay", onCanPlay, { once: true });

        if (leftEl.readyState >= 2 && rightEl.readyState >= 2)
            onCanPlay();
    }, [left, right, selected]);

    // Handle mute / play logic when selection changes or overlay is dismissed
    useEffect(() => {
        const leftAudio = audioLeftRef.current;
        const rightAudio = audioRightRef.current;
        if (!leftAudio || !rightAudio) return;

        if (!selected) {
            leftAudio.volume = 0;
            rightAudio.volume = 0;
            return;
        }

        // Do not start playback while the transition overlay is visible
        if (showOverlay) return;

        if (leftAudio.paused) leftAudio.play().catch(() => { });
        if (rightAudio.paused) rightAudio.play().catch(() => { });

        // Adjust volume depending on user selection (fade out the unselected one)
        leftAudio.volume = selected === "left" ? 1.0 : 0.0;
        rightAudio.volume = selected === "right" ? 1.0 : 0.0;
    }, [selected, showOverlay]);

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

    // Change audio when radio button is changed 
    const handleSelect = (side: "left" | "right") => {
        const leftAudio = audioLeftRef.current;
        const rightAudio = audioRightRef.current;

        const targetTime = Math.max(leftAudio.currentTime, sharedTimeRef.current);

        if (side === "left") {
            leftAudio.volume = 1;
            rightAudio.volume = 0;
        } else {
            rightAudio.volume = 1;
            leftAudio.volume = 0;
        }

        // Ensure playback
        if (leftAudio.paused) leftAudio.play().catch(e => console.log("Left play error:", e));
        if (rightAudio.paused) rightAudio.play().catch(e => console.log("Right play error:", e));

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

    // Dynamic button order based on single vs multi column layout 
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
            <div className="card" style={{ position: "relative" }}>
                {/* Transition overlay: shown for at least 650ms between iteration changes.
                    Fills the card (top/left/right/bottom: 0) so it centers relative to the
                    card itself rather than the viewport, regardless of the TopBar height. */}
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
                        <span style={{ fontSize: "20px" }}>{t.loadingIteration}</span>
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