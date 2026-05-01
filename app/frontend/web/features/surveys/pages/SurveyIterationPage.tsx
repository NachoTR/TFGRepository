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

    // Ref that mirrors `selected` so async canplaythrough callbacks can read the
    // current selection without stale closure values.
    const selectedRef = useRef<"left" | "right" | null>(null);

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

    // Keep selectedRef in sync with the selected state
    useEffect(() => {
        selectedRef.current = selected;
    }, [selected]);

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

        const onLeftCanPlayThrough = () => {
            leftReady = true;
            checkBothReady();
        };

        const onRightCanPlayThrough = () => {
            rightReady = true;
            checkBothReady();
        };

        // Use readyState >= 4 (HAVE_ENOUGH_DATA) so the full audio is buffered
        // before unlocking, preventing seeks to advanced timestamps from stalling.
        if (leftEl.readyState >= 4) {
            leftReady = true;
        } else {
            leftEl.addEventListener('canplaythrough', onLeftCanPlayThrough, { once: true });
        }

        if (rightEl.readyState >= 4) {
            rightReady = true;
        } else {
            rightEl.addEventListener('canplaythrough', onRightCanPlayThrough, { once: true });
        }

        checkBothReady();

        return () => {
            leftEl.removeEventListener('canplaythrough', onLeftCanPlayThrough);
            rightEl.removeEventListener('canplaythrough', onRightCanPlayThrough);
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
                    // Capture time from the old active elements BEFORE swapping refs,
                    // so we read the currently-playing position, not the new audio's 0.
                    sharedTimeRef.current = Math.max(leftActive.currentTime, rightActive.currentTime);
                    const time = sharedTimeRef.current;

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

                    audioLeftRef.current.currentTime = time;
                    audioRightRef.current.currentTime = time;

                    audioLeftRef.current.loop = true;
                    audioRightRef.current.loop = true;

                    // Left is always pre-selected on a new iteration; set volumes accordingly
                    audioLeftRef.current.volume = 1.0;
                    audioRightRef.current.volume = 0.0;

                    // Hide overlay first so showOverlayRef is false before play() calls
                    showOverlayRef.current = false;
                    setShowOverlay(false);

                    audioLeftRef.current.play().catch(() => { });
                    audioRightRef.current.play().catch(() => { });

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
                // Always pre-select left on a new iteration
                setSelected("left");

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

            // After commit, unlock buttons and mark audios as ready
            loadingNewAudioRef.current = false;
            setAudiosReady(true);
            setButtonsLocked(false);
        }
    }, [showOverlay, overlayMinTimeElapsed, pendingAudioReady]);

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

    // Load audio into preload slots and mark pending audio as ready when both are fully buffered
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

        // Use readyState >= 4 (HAVE_ENOUGH_DATA) so the full audio is buffered
        // before unlocking, preventing seeks to advanced timestamps from stalling.
        let leftReady = preloadLeft.readyState >= 4;
        let rightReady = preloadRight.readyState >= 4;

        const markReady = () => {
            if (leftReady && rightReady && !pendingAudioReadyRef.current) {
                pendingAudioReadyRef.current = true;
                setPendingAudioReady(true);
            }
        };

        const onLeftCanPlayThrough = () => { leftReady = true; markReady(); };
        const onRightCanPlayThrough = () => { rightReady = true; markReady(); };

        if (!leftReady) preloadLeft.addEventListener("canplaythrough", onLeftCanPlayThrough, { once: true });
        if (!rightReady) preloadRight.addEventListener("canplaythrough", onRightCanPlayThrough, { once: true });

        markReady();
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

    // Update audio sources when left/right URLs change (for initial load or goBack).
    // `selected` is intentionally NOT a dependency: selection changes are handled
    // exclusively by the mute/play effect below. Including it here would cause this
    // effect to re-run after setSelected("left") fires from the overlay commit,
    // falling through to the NORMAL PATH and reloading the already-playing audio.
    useEffect(() => {
        const leftEl = audioLeftRef.current;
        const rightEl = audioRightRef.current;
        if (!leftEl || !rightEl || !left || !right) return;

        // SEAMLESS PATH: the overlay commit already swapped refs, set currentTime,
        // set volumes, and called play(). Nothing left to do here.
        if (seamlessRef.current) {
            seamlessRef.current = false;
            return;
        }

        // PRELOAD-SWAP PATH (goBack)
        if (loadingNewAudioRef.current) {
            const preloadLeft = preloadLeftRef.current;
            const preloadRight = preloadRightRef.current;
            if (!preloadLeft || !preloadRight) return;

            leftEl.volume = 0;
            rightEl.volume = 0;

            preloadLeft.pause();
            preloadRight.pause();
            preloadLeft.src = left;
            preloadRight.src = right;
            if (left) preloadLeft.load();
            if (right) preloadRight.load();

            // Use readyState >= 4 (HAVE_ENOUGH_DATA) so the full audio is buffered
            // before swapping, preventing seeks to advanced timestamps from stalling.
            let preloadLeftReady = preloadLeft.readyState >= 4;
            let preloadRightReady = preloadRight.readyState >= 4;

            const doSwap = () => {
                const time = sharedTimeRef.current ?? 0;
                preloadLeft.currentTime = time;
                preloadRight.currentTime = time;
                preloadLeft.muted = false;
                preloadRight.muted = false;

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

                if (!showOverlayRef.current) {
                    audioLeftRef.current.play().catch(() => { });
                    audioRightRef.current.play().catch(() => { });
                }
            };

            const onLeftCanPlayThrough = () => { preloadLeftReady = true; if (preloadRightReady) doSwap(); };
            const onRightCanPlayThrough = () => { preloadRightReady = true; if (preloadLeftReady) doSwap(); };

            if (!preloadLeftReady) preloadLeft.addEventListener("canplaythrough", onLeftCanPlayThrough, { once: true });
            if (!preloadRightReady) preloadRight.addEventListener("canplaythrough", onRightCanPlayThrough, { once: true });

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

        leftEl.volume = 0;
        rightEl.volume = 0;

        // Use a single shared flag so only one canplaythrough handler fires the setup,
        // preventing double-execution when both elements fire the event close together.
        let setupDone = false;
        const onCanPlayThrough = () => {
            if (setupDone) return;
            // Wait until both are fully buffered before seeking
            if (leftEl.readyState < 4 || rightEl.readyState < 4) return;
            setupDone = true;

            const time = sharedTimeRef.current ?? 0;
            leftEl.currentTime = time;
            rightEl.currentTime = time;
            leftEl.muted = false;
            rightEl.muted = false;

            // Start playback immediately if the user already selected a side while
            // audio was still loading (common on the very first iteration).
            if (selectedRef.current !== null) {
                leftEl.volume = selectedRef.current === "left" ? 1.0 : 0.0;
                rightEl.volume = selectedRef.current === "right" ? 1.0 : 0.0;
                leftEl.play().catch(() => { });
                rightEl.play().catch(() => { });
            }

            leftEl.removeEventListener("canplaythrough", onCanPlayThrough);
            rightEl.removeEventListener("canplaythrough", onCanPlayThrough);
        };

        leftEl.addEventListener("canplaythrough", onCanPlayThrough, { once: true });
        rightEl.addEventListener("canplaythrough", onCanPlayThrough, { once: true });

        if (leftEl.readyState >= 4 && rightEl.readyState >= 4)
            onCanPlayThrough();
    }, [left, right]);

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

        // Align both audios to the same currentTime before switching volumes to avoid drift-induced repetition
        if (leftAudio && rightAudio) {
            // Determine which audio is currently active (volume > 0)
            let activeTime = null;
            if (leftAudio.volume > 0 && !leftAudio.paused) {
                activeTime = leftAudio.currentTime;
            } else if (rightAudio.volume > 0 && !rightAudio.paused) {
                activeTime = rightAudio.currentTime;
            } else if (selected) {
                // If no volume > 0 but a side was selected, use that side's currentTime
                activeTime = selected === "left" ? leftAudio.currentTime : rightAudio.currentTime;
            }
            if (activeTime !== null) {
                // Only seek if the other audio's currentTime differs significantly (more than 20ms)
                const otherTime = side === "left" ? rightAudio.currentTime : leftAudio.currentTime;
                if (Math.abs(otherTime - activeTime) > 0.02) {
                    leftAudio.currentTime = activeTime;
                    rightAudio.currentTime = activeTime;
                }
            }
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

    // Function to check and update column layout
    const updateColumnLayout = () => {
        const container = buttonContainerRef.current;
        if (!container) return;

        // Get all direct button children (the buttons inside the container)
        const buttons = Array.from(container.children) as HTMLElement[];
        if (buttons.length < 2) return;

        const firstRect = buttons[0].getBoundingClientRect();
        const secondRect = buttons[1].getBoundingClientRect();

        // If the second button is not on the same row (top differs significantly), it's single column.
        const single = Math.abs(secondRect.top - firstRect.top) > 5; // tolerance for subpixel differences
        setIsSingleColumn(single);
    };

    // Effect to detect column layout changes
    useEffect(() => {
        // Initial check after component mounts and whenever dependencies change
        const timer = setTimeout(() => {
            updateColumnLayout();
        }, 100); // Small delay to ensure DOM is fully rendered

        // Setup resize observer to detect container size changes
        const container = buttonContainerRef.current;
        let resizeObserver: ResizeObserver | null = null;

        if (container) {
            resizeObserver = new ResizeObserver(() => {
                updateColumnLayout();
            });
            resizeObserver.observe(container);
        }

        // Also listen to window resize events
        window.addEventListener('resize', updateColumnLayout);

        return () => {
            clearTimeout(timer);
            if (resizeObserver) {
                resizeObserver.disconnect();
            }
            window.removeEventListener('resize', updateColumnLayout);
        };
    }, [left, right, initialLoadComplete]); // Re-run when content changes or initial load completes

    // Additional effect to re-run layout detection after initialLoadComplete becomes true
    useEffect(() => {
        if (initialLoadComplete) {
            // Give the DOM a moment to fully render the buttons before checking layout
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

    // Order depends on layout: single column (mobile) -> [next, prev, stop, cancel]; multi column (desktop) -> [prev, next, stop, cancel]
    const getOrderedButtons = () => {
        if (isSingleColumn) {
            // Mobile layout: Next first, then Previous
            return [nextButton, prevButton, stopButton, cancelButton];
        } else {
            // Desktop layout: Previous first, then Next
            return [prevButton, nextButton, stopButton, cancelButton];
        }
    };

    return (
        <div className="container">
            {/* Audio elements are always rendered outside any conditional so refs remain
                stable across the loading → ready transition and never point to stale
                elements after initialLoadComplete flips to true. */}
            <audio ref={preloadLeftRef} preload="auto" style={{ display: "none" }} />
            <audio ref={preloadRightRef} preload="auto" style={{ display: "none" }} />
            <audio ref={audioLeftRef} loop style={{ display: "none" }} />
            <audio ref={audioRightRef} loop style={{ display: "none" }} />

            {!initialLoadComplete ? (
                // Show loading text until the first comparison's audio is fully ready
                <div>{t.loading}</div>
            ) : (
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