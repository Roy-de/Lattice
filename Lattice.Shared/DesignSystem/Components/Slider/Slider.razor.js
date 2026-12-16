
const sliders = new Map();
let nextSliderId = 1;

const clamp = (value, min, max) =>
    Math.min(Math.max(value, min), max);

function normalizeValue(value, min, max, step) {
    const clamped = clamp(value, min, max);
    const steps = Math.round((clamped - min) / step);

    const normalized = min + steps * step;

    return clamp(normalized, min, max);
}

function formatValue(value) {
    return Number(value.toPrecision(12)).toString();
}

function getProgress(value, min, max) {
    if (max <= min) return 0;

    return ((value - min) / (max - min)) * 100;
}

function render(state) {
    const {
        track,
        fill,
        thumb,
        valueElement,
        editor,
        value,
        min,
        max,
        step
    } = state;

    const progress = getProgress(value, min, max);

    track.style.setProperty("--progress", `${progress}%`);

    track.setAttribute("aria-valuenow", String(value));
    track.setAttribute("aria-valuetext", formatValue(value));

    if (valueElement) {
        valueElement.textContent = formatValue(value);
    }

    if (editor) {
        editor.min = String(min);
        editor.max = String(max);
        editor.step = String(step);

        if (!state.editing) {
            editor.value = formatValue(value);
        }
    }
}

function notifyValueChanged(state) {
    if (state.disposed) return;

    state.dotNetReference
        .invokeMethodAsync("HandleValueChanged", state.value)
        .catch(error => {
            if (!state.disposed) {
                console.error("Slider value callback failed.", error);
            }
        });
}

function setValue(state, value, notify = true) {
    if (state.disabled || state.readOnly) return;

    if (!Number.isFinite(value)) return;

    const normalized = normalizeValue(
        value,
        state.min,
        state.max,
        state.step
    );

    if (normalized === state.value) return;

    state.value = normalized;

    render(state);

    if (notify) {
        scheduleValueNotification(state);
    }
}

/* =========================================================
   POINTER POSITION
   ========================================================= */

function getValueFromPointer(state, event) {
    const { track, min, max } = state;

    const rect = track.getBoundingClientRect();
    const styles = getComputedStyle(track);

    const borderLeft = parseFloat(styles.borderLeftWidth) || 0;
    const borderRight = parseFloat(styles.borderRightWidth) || 0;

    const paddingLeft = parseFloat(styles.paddingLeft) || 0;
    const paddingRight = parseFloat(styles.paddingRight) || 0;

    const start = rect.left + borderLeft + paddingLeft;
    const end = rect.right - borderRight - paddingRight;

    const usableWidth = end - start;

    if (usableWidth <= 0) return state.value;

    const percentage = clamp(
        (event.clientX - start) / usableWidth,
        0,
        1
    );

    return min + percentage * (max - min);
}

/* =========================================================
   DRAGGING
   ========================================================= */

function startDragging(state, event) {
    if (state.disabled || state.readOnly || state.editing) return;
    if (event.button !== 0) return;

    event.preventDefault();

    state.dragging = true;
    state.pointerId = event.pointerId;

    state.track.dataset.dragging = "true";

    try {
        state.track.setPointerCapture(event.pointerId);
    } catch {
        // Pointer capture may be unavailable if the pointer is no longer active.
    }

    setValue(
        state,
        getValueFromPointer(state, event)
    );
}

function moveDragging(state, event) {
    if (!state.dragging) return;
    if (event.pointerId !== state.pointerId) return;

    setValue(
        state,
        getValueFromPointer(state, event)
    );
}

function stopDragging(state, event) {
    if (!state.dragging) return;
    if (event && event.pointerId !== state.pointerId) return;

    const pointerId = state.pointerId;

    state.dragging = false;
    state.pointerId = null;

    state.track.dataset.dragging = "false";

    if (
        pointerId !== null &&
        state.track.hasPointerCapture(pointerId)
    ) {
        try {
            state.track.releasePointerCapture(pointerId);
        } catch {
            // Capture may already have been released.
        }
    }
}

/* =========================================================
   KEYBOARD
   ========================================================= */

function handleTrackKeyDown(state, event) {
    if (state.disabled || state.readOnly || state.editing) return;

    let nextValue = state.value;

    const multiplier = event.shiftKey ? 10 : 1;
    const increment = state.step * multiplier;

    switch (event.key) {
        case "ArrowRight":
        case "ArrowUp":
            nextValue += increment;
            break;

        case "ArrowLeft":
        case "ArrowDown":
            nextValue -= increment;
            break;

        case "Home":
            nextValue = state.min;
            break;

        case "End":
            nextValue = state.max;
            break;

        default:
            return;
    }

    event.preventDefault();

    setValue(state, nextValue);
}

/* =========================================================
   INLINE VALUE EDITOR
   ========================================================= */

function startEditing(state) {
    if (state.disabled || state.readOnly || state.editing) return;

    const { editor, track } = state;

    if (!editor) return;

    state.editing = true;
    state.editingOriginalValue = state.value;

    track.dataset.editing = "true";

    editor.value = formatValue(state.value);
    editor.hidden = false;

    editor.focus();
    editor.select();
}

function finishEditing(state, commit) {
    if (!state.editing) return;

    const { editor, track } = state;

    if (!editor) return;

    const wasEditing = state.editing;

    // Set this first so the blur event cannot commit twice.
    state.editing = false;

    if (commit) {
        const parsedValue = Number(editor.value);

        if (Number.isFinite(parsedValue)) {
            setValue(state, parsedValue);
        }
    } else {
        state.value = state.editingOriginalValue;
    }

    track.dataset.editing = "false";

    editor.hidden = true;

    render(state);

    if (wasEditing) {
        track.focus({ preventScroll: true });
    }
}

function handleEditorKeyDown(state, event) {
    switch (event.key) {
        case "Enter":
            event.preventDefault();
            event.stopPropagation();
            finishEditing(state, true);
            break;

        case "Escape":
            event.preventDefault();
            event.stopPropagation();
            finishEditing(state, false);
            break;
    }
}

/* =========================================================
   EVENT HANDLERS
   ========================================================= */

function attachEvents(state) {
    const { track, editor } = state;

    state.handlers = {
        pointerdown: event => startDragging(state, event),

        pointermove: event => moveDragging(state, event),

        pointerup: event => stopDragging(state, event),

        pointercancel: event => stopDragging(state, event),

        lostpointercapture: event => stopDragging(state, event),

        keydown: event => handleTrackKeyDown(state, event),

        dblclick: () => startEditing(state),

        editorKeydown: event => handleEditorKeyDown(state, event),

        editorBlur: () => finishEditing(state, true)
    };

    track.addEventListener("pointerdown", state.handlers.pointerdown);
    track.addEventListener("pointermove", state.handlers.pointermove);
    track.addEventListener("pointerup", state.handlers.pointerup);
    track.addEventListener("pointercancel", state.handlers.pointercancel);
    track.addEventListener("lostpointercapture", state.handlers.lostpointercapture);
    track.addEventListener("keydown", state.handlers.keydown);
    track.addEventListener("dblclick", state.handlers.dblclick);

    if (editor) {
        editor.addEventListener("keydown", state.handlers.editorKeydown);
        editor.addEventListener("blur", state.handlers.editorBlur);
    }
}

function detachEvents(state) {
    const { track, editor, handlers } = state;

    if (!handlers) return;

    track.removeEventListener("pointerdown", handlers.pointerdown);
    track.removeEventListener("pointermove", handlers.pointermove);
    track.removeEventListener("pointerup", handlers.pointerup);
    track.removeEventListener("pointercancel", handlers.pointercancel);
    track.removeEventListener("lostpointercapture", handlers.lostpointercapture);
    track.removeEventListener("keydown", handlers.keydown);
    track.removeEventListener("dblclick", handlers.dblclick);

    if (editor) {
        editor.removeEventListener("keydown", handlers.editorKeydown);
        editor.removeEventListener("blur", handlers.editorBlur);
    }

    state.handlers = null;
}

/* =========================================================
   PUBLIC INTEROP API
   ========================================================= */

export function attach(
    track,
    dotNetReference,
    min,
    max,
    step,
    value,
    disabled,
    readOnly
) {
    const state = {
        track,
        fill: track.querySelector(".slider__fill"),
        thumb: track.querySelector(".slider__thumb"),
        valueElement: track.parentElement.querySelector(".slider__value"),
        editor: track.querySelector(".slider__editor"),

        dotNetReference,

        min,
        max,
        step,

        value: normalizeValue(value, min, max, step),

        disabled,
        readOnly,

        dragging: false,
        pointerId: null,

        editing: false,
        editingOriginalValue: value,

        disposed: false,
        handlers: null
    };

    const id = nextSliderId++;

    sliders.set(id, state);

    attachEvents(state);
    render(state);
    notificationFrame: null,

    track.dataset.dragging = "false";
    track.dataset.editing = "false";

    return id;
}

function scheduleValueNotification(state) {
    if (state.notificationFrame !== null) return;

    state.notificationFrame = requestAnimationFrame(() => {
        state.notificationFrame = null;

        if (!state.disposed) {
            notifyValueChanged(state);
        }
    });
}

export function update(
    id,
    min,
    max,
    step,
    value,
    disabled,
    readOnly
) {
    const state = sliders.get(id);

    if (!state || state.disposed) return;

    const rangeChanged =
        state.min !== min ||
        state.max !== max ||
        state.step !== step;

    state.min = min;
    state.max = max;
    state.step = step;

    state.disabled = disabled;
    state.readOnly = readOnly;

    if (disabled || readOnly) {
        stopDragging(state);

        if (state.editing) {
            finishEditing(state, false);
        }
    }

    // Only replace the current value when the parent supplies a
    // different value, or when the range/step configuration changes.
    const normalizedValue = normalizeValue(value, min, max, step);

    // While dragging, JavaScript owns the live interaction value.
    // Blazor may still be processing an earlier ValueChanged callback.
    if (!state.dragging) {
        if (rangeChanged || normalizedValue !== state.value) {
            state.value = normalizedValue;
        }
    }

    render(state);

    state.track.tabIndex = disabled ? -1 : 0;
    state.track.setAttribute("aria-disabled", String(disabled));
    state.track.setAttribute("aria-readonly", String(readOnly));
}

export function detach(id) {
    const state = sliders.get(id);

    if (!state) return;

    state.disposed = true;

    stopDragging(state);

    if (state.editing) {
        state.editing = false;
        state.track.dataset.editing = "false";
    }

    if (state.notificationFrame !== null) {
        cancelAnimationFrame(state.notificationFrame);
        state.notificationFrame = null;
    }
    
    detachEvents(state);

    sliders.delete(id);
}
