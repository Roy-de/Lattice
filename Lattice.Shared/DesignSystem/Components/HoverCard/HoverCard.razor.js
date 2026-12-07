const instances = new Map();

const GAP = 8;
const VIEWPORT_MARGIN = 8;

function clearTimers(state) {
    clearTimeout(state.openTimer);
    clearTimeout(state.closeTimer);

    state.openTimer = null;
    state.closeTimer = null;
}

function isInsideInteractionBoundary(state) {
    return state.root.matches(":hover") ||
        state.root.contains(document.activeElement);
}

function scheduleOpen(state) {
    clearTimeout(state.closeTimer);

    if (state.disabled || state.isOpen)
        return;

    clearTimeout(state.openTimer);

    state.openTimer = setTimeout(() => {
        if (!state.disabled) {
            state.dotNet.invokeMethodAsync("OnHoverEnter");
        }
    }, state.openDelay);
}

function scheduleClose(state) {
    clearTimeout(state.openTimer);
    clearTimeout(state.closeTimer);

    state.closeTimer = setTimeout(() => {
        if (!state.isOpen)
            return;

        if (isInsideInteractionBoundary(state))
            return;

        state.dotNet.invokeMethodAsync("OnHoverLeave");
    }, state.closeDelay);
}

function getPosition(state) {
    const { trigger, panel, position, alignment } = state;

    const triggerRect = trigger.getBoundingClientRect();
    const panelRect = panel.getBoundingClientRect();

    const panelWidth = panelRect.width;
    const panelHeight = panelRect.height;

    const viewportWidth = window.innerWidth;
    const viewportHeight = window.innerHeight;

    let resolvedPosition = position.toLowerCase();

    const available = {
        top: triggerRect.top,
        bottom: viewportHeight - triggerRect.bottom,
        left: triggerRect.left,
        right: viewportWidth - triggerRect.right
    };

    if (resolvedPosition === "auto") {
        const fits = {
            top: available.top >= panelHeight + GAP,
            bottom: available.bottom >= panelHeight + GAP,
            left: available.left >= panelWidth + GAP,
            right: available.right >= panelWidth + GAP
        };

        if (fits.bottom) {
            resolvedPosition = "bottom";
        } else if (fits.top) {
            resolvedPosition = "top";
        } else if (fits.right && panelWidth > panelHeight) {
            resolvedPosition = "right";
        } else if (fits.left && panelWidth > panelHeight) {
            resolvedPosition = "left";
        } else {
            resolvedPosition =
                available.bottom >= available.top ? "bottom" : "top";
        }
    }

    // Flip when an explicitly requested position does not fit.
    if (resolvedPosition === "bottom" &&
        available.bottom < panelHeight + GAP &&
        available.top > available.bottom) {
        resolvedPosition = "top";
    } else if (resolvedPosition === "top" &&
        available.top < panelHeight + GAP &&
        available.bottom > available.top) {
        resolvedPosition = "bottom";
    } else if (resolvedPosition === "right" &&
        available.right < panelWidth + GAP &&
        available.left > available.right) {
        resolvedPosition = "left";
    } else if (resolvedPosition === "left" &&
        available.left < panelWidth + GAP &&
        available.right > available.left) {
        resolvedPosition = "right";
    }

    let x = 0;
    let y = 0;

    if (resolvedPosition === "top" ||
        resolvedPosition === "bottom") {

        y = resolvedPosition === "bottom"
            ? triggerRect.bottom + GAP
            : triggerRect.top - panelHeight - GAP;

        if (alignment === "center") {
            x = triggerRect.left +
                (triggerRect.width - panelWidth) / 2;
        } else if (alignment === "end") {
            x = triggerRect.right - panelWidth;
        } else {
            x = triggerRect.left;
        }
    } else {
        x = resolvedPosition === "right"
            ? triggerRect.right + GAP
            : triggerRect.left - panelWidth - GAP;

        if (alignment === "center") {
            y = triggerRect.top +
                (triggerRect.height - panelHeight) / 2;
        } else if (alignment === "end") {
            y = triggerRect.bottom - panelHeight;
        } else {
            y = triggerRect.top;
        }
    }

    x = Math.max(
        VIEWPORT_MARGIN,
        Math.min(x, viewportWidth - panelWidth - VIEWPORT_MARGIN)
    );

    y = Math.max(
        VIEWPORT_MARGIN,
        Math.min(y, viewportHeight - panelHeight - VIEWPORT_MARGIN)
    );

    return { x, y, position: resolvedPosition };
}

function positionPanel(state) {
    if (!state.isOpen || state.panel.hidden)
        return;

    const result = getPosition(state);

    state.panel.style.left = `${result.x}px`;
    state.panel.style.top = `${result.y}px`;
    state.panel.dataset.position = result.position;
}

function handlePointerEnter(state) {
    if (state.disabled)
        return;

    scheduleOpen(state);
}

function handlePointerLeave(state) {
    scheduleClose(state);
}

function handleFocusIn(state) {
    clearTimeout(state.closeTimer);

    if (state.suppressFocusOpen) {
        state.suppressFocusOpen = false;
        return;
    }

    if (!state.disabled) {
        state.dotNet.invokeMethodAsync("OnFocusEnter");
    }
}

function handleFocusOut(state, event) {
    if (event.relatedTarget &&
        state.root.contains(event.relatedTarget)) {
        return;
    }

    scheduleClose(state);
}

function handleKeyDown(state, event) {
    if (event.key === "Escape" &&
        state.isOpen &&
        state.closeOnEscape) {

        event.preventDefault();
        event.stopPropagation();

        clearTimers(state);

        state.suppressFocusOpen = true;

        state.dotNet.invokeMethodAsync("OnEscape")
            .then(() => {
                state.trigger.focus({
                    preventScroll: true
                });
            });

        return;
    }

    // Make a plain trigger wrapper keyboard-activatable.
    if (event.target === state.trigger &&
        (event.key === "Enter" || event.key === " ")) {

        event.preventDefault();

        state.dotNet.invokeMethodAsync("OnTriggerKeyActivate");
    }
}

function handleOutsidePointerDown(state, event) {
    if (!state.isOpen ||
        !state.closeOnOutsideClick ||
        state.root.contains(event.target)) {
        return;
    }

    clearTimers(state);
    state.dotNet.invokeMethodAsync("OnOutsideClick");
}

function handleViewportChange(state) {
    positionPanel(state);
}

export function initialize(root, trigger, panel, dotNet) {
    if (instances.has(root))
        return;

    const state = {
        root,
        trigger,
        panel,
        dotNet,

        isOpen: false,
        disabled: false,

        position: "Auto",
        alignment: "Start",

        openDelay: 300,
        closeDelay: 150,

        closeOnOutsideClick: true,
        closeOnEscape: true,

        openTimer: null,
        closeTimer: null,

        suppressFocusOpen: false,

        pointerEnter: null,
        pointerLeave: null,
        focusIn: null,
        focusOut: null,
        keyDown: null,
        outsidePointerDown: null,
        viewportChange: null
    };

    state.pointerEnter = () => handlePointerEnter(state);
    state.pointerLeave = () => handlePointerLeave(state);

    state.focusIn = () => handleFocusIn(state);
    state.focusOut = event => handleFocusOut(state, event);

    state.keyDown = event => handleKeyDown(state, event);

    state.outsidePointerDown =
        event => handleOutsidePointerDown(state, event);

    state.viewportChange =
        () => handleViewportChange(state);

    root.addEventListener("pointerenter", state.pointerEnter);
    root.addEventListener("pointerleave", state.pointerLeave);

    root.addEventListener("focusin", state.focusIn);
    root.addEventListener("focusout", state.focusOut);

    root.addEventListener("keydown", state.keyDown);

    document.addEventListener(
        "pointerdown",
        state.outsidePointerDown,
        true
    );

    window.addEventListener("resize", state.viewportChange);
    document.addEventListener(
        "scroll",
        state.viewportChange,
        true
    );

    instances.set(root, state);
}

export function sync(
    root,
    trigger,
    panel,
    isOpen,
    position,
    alignment,
    disabled,
    openDelay,
    closeDelay,
    closeOnOutsideClick,
    closeOnEscape
) {
    const state = instances.get(root);

    if (!state)
        return;

    state.trigger = trigger;
    state.panel = panel;

    state.position = position;
    state.alignment = alignment;

    state.disabled = disabled;

    state.openDelay = openDelay;
    state.closeDelay = closeDelay;

    state.closeOnOutsideClick = closeOnOutsideClick;
    state.closeOnEscape = closeOnEscape;

    state.isOpen = isOpen && !disabled;

    panel.classList.toggle("hover-card__panel--open", state.isOpen);

    if (state.isOpen) {
        requestAnimationFrame(() => positionPanel(state));
    } else {
        clearTimers(state);
    }
}

export function dispose(root) {
    const state = instances.get(root);

    if (!state)
        return;

    clearTimers(state);

    root.removeEventListener("pointerenter", state.pointerEnter);
    root.removeEventListener("pointerleave", state.pointerLeave);

    root.removeEventListener("focusin", state.focusIn);
    root.removeEventListener("focusout", state.focusOut);

    root.removeEventListener("keydown", state.keyDown);

    document.removeEventListener(
        "pointerdown",
        state.outsidePointerDown,
        true
    );

    window.removeEventListener("resize", state.viewportChange);

    document.removeEventListener(
        "scroll",
        state.viewportChange,
        true
    );

    instances.delete(root);
}