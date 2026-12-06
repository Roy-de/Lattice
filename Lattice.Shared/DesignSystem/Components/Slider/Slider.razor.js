
const activeSliders = new Map();
let nextId = 0;

function clamp(value, min, max) {
    return Math.min(max, Math.max(min, value));
}

function getPercentage(value, min, max) {
    if (max <= min)
        return 0;

    return clamp((value - min) / (max - min), 0, 1);
}

function normalizeValue(value, min, max, step) {
    if (max <= min)
        return min;

    value = clamp(value, min, max);

    const steps = Math.round((value - min) / step);

    const normalized = min + steps * step;

    return clamp(normalized, min, max);
}

function renderPosition(slider, value) {
    const normalized = normalizeValue(
        value,
        slider.min,
        slider.max,
        slider.step
    );

    const percentage = getPercentage(
        normalized,
        slider.min,
        slider.max
    );

    const position = `${percentage * 100}%`;

    if (slider.orientation === "horizontal") {
        slider.fill.style.width = position;
        slider.thumb.style.left = position;
    } else {
        slider.fill.style.height = position;
        slider.thumb.style.bottom = position;
    }

    slider.currentValue = normalized;
}

function getValueFromPointer(slider, event) {
    const rect = slider.track.getBoundingClientRect();

    const percentage = slider.orientation === "horizontal"
        ? clamp((event.clientX - rect.left) / rect.width, 0, 1)
        : clamp((rect.bottom - event.clientY) / rect.height, 0, 1);

    const rawValue = slider.min + percentage * (slider.max - slider.min);

    return normalizeValue(
        rawValue,
        slider.min,
        slider.max,
        slider.step
    );
}

function notifyValue(slider, value) {
    slider.dotNetReference.invokeMethodAsync(
        "HandlePointerValue",
        value
    );
}

function flushPendingValue(slider) {
    if (slider.animationFrame !== null) {
        cancelAnimationFrame(slider.animationFrame);
        slider.animationFrame = null;
    }

    if (slider.pendingValue !== null) {
        const value = slider.pendingValue;
        slider.pendingValue = null;

        if (value !== slider.lastNotifiedValue) {
            slider.lastNotifiedValue = value;

            slider.dotNetReference.invokeMethodAsync(
                "HandlePointerValue",
                value
            );
        }
    }
}

function queueValue(slider, value) {
    slider.pendingValue = value;

    if (slider.animationFrame !== null)
        return;

    slider.animationFrame = requestAnimationFrame(() => {
        slider.animationFrame = null;

        const pending = slider.pendingValue;
        slider.pendingValue = null;

        if (pending === null || pending === slider.lastNotifiedValue)
            return;

        slider.lastNotifiedValue = pending;

        slider.dotNetReference.invokeMethodAsync(
            "HandlePointerValue",
            pending
        );
    });
}

function handlePointerDown(slider, event) {
    if (slider.disabled || slider.readOnly || event.button !== 0)
        return;

    event.preventDefault();

    slider.track.setPointerCapture(event.pointerId);
    slider.dragging = true;

    slider.track.classList.add("slider--dragging");

    const value = getValueFromPointer(slider, event);

    renderPosition(slider, value);
    queueValue(slider, value);
}

function handlePointerMove(slider, event) {
    if (!slider.dragging)
        return;

    const value = getValueFromPointer(slider, event);

    renderPosition(slider, value);
    queueValue(slider, value);
}

function handlePointerUp(slider, event) {
    if (!slider.dragging)
        return;

    slider.dragging = false;

    flushPendingValue(slider);

    slider.track.classList.remove("slider--dragging");

    if (slider.track.hasPointerCapture(event.pointerId))
        slider.track.releasePointerCapture(event.pointerId);
}

function attachListeners(slider) {
    const { track } = slider;

    slider.handlePointerDown = event => handlePointerDown(slider, event);
    slider.handlePointerMove = event => handlePointerMove(slider, event);
    slider.handlePointerUp = event => handlePointerUp(slider, event);
    slider.handlePointerCancel = event => handlePointerUp(slider, event);
    slider.handleLostPointerCapture = event => handlePointerUp(slider, event);

    track.addEventListener("pointerdown", slider.handlePointerDown);
    track.addEventListener("pointermove", slider.handlePointerMove);
    track.addEventListener("pointerup", slider.handlePointerUp);
    track.addEventListener("pointercancel", slider.handlePointerCancel);
    track.addEventListener("lostpointercapture", slider.handleLostPointerCapture);
}

function detachListeners(slider) {
    const { track } = slider;

    track.removeEventListener("pointerdown", slider.handlePointerDown);
    track.removeEventListener("pointermove", slider.handlePointerMove);
    track.removeEventListener("pointerup", slider.handlePointerUp);
    track.removeEventListener("pointercancel", slider.handlePointerCancel);
    track.removeEventListener("lostpointercapture", slider.handleLostPointerCapture);

    if (slider.animationFrame !== null) {
        cancelAnimationFrame(slider.animationFrame);
        slider.animationFrame = null;
    }
}

export function attach(
    track,
    fill,
    thumb,
    dotNetReference,
    min,
    max,
    step,
    orientation,
    value,
    disabled,
    readOnly
) {
    const slider = {
        track,
        fill,
        thumb,
        dotNetReference,
        min,
        max,
        step,
        orientation,
        disabled,
        readOnly,
        dragging: false,
        pendingValue: null,
        animationFrame: null,
        lastNotifiedValue: null,
        currentValue: value
    };

    const id = ++nextId;

    attachListeners(slider);

    // Initial visual position is set immediately.
    renderPosition(slider, value);

    activeSliders.set(id, slider);

    return id;
}

export function update(
    id,
    min,
    max,
    step,
    orientation,
    value,
    disabled,
    readOnly
) {
    const slider = activeSliders.get(id);

    if (!slider)
        return;

    slider.min = min;
    slider.max = max;
    slider.step = step;
    slider.orientation = orientation;
    slider.disabled = disabled;
    slider.readOnly = readOnly;

    if (!slider.dragging)
        renderPosition(slider, value);
}

export function detach(id) {
    const slider = activeSliders.get(id);

    if (!slider)
        return;

    flushPendingValue(slider);
    detachListeners(slider);

    slider.track.classList.remove("slider--dragging");

    activeSliders.delete(id);
}
