
const instances = new WeakMap();

const GAP = 10;
const VIEWPORT_PADDING = 12;
const ARROW_PADDING = 16;

function getPosition(side, alignment, triggerRect, tooltipRect) {
    let x;
    let y;

    const horizontalAlignment = {
        start: triggerRect.left,
        center: triggerRect.left + (triggerRect.width - tooltipRect.width) / 2,
        end: triggerRect.right - tooltipRect.width
    };

    const verticalAlignment = {
        start: triggerRect.top,
        center: triggerRect.top + (triggerRect.height - tooltipRect.height) / 2,
        end: triggerRect.bottom - tooltipRect.height
    };

    switch (side) {
        case "top":
            x = horizontalAlignment[alignment];
            y = triggerRect.top - tooltipRect.height - GAP;
            break;

        case "bottom":
            x = horizontalAlignment[alignment];
            y = triggerRect.bottom + GAP;
            break;

        case "left":
            x = triggerRect.left - tooltipRect.width - GAP;
            y = verticalAlignment[alignment];
            break;

        case "right":
            x = triggerRect.right + GAP;
            y = verticalAlignment[alignment];
            break;

        default:
            x = horizontalAlignment.center;
            y = triggerRect.top - tooltipRect.height - GAP;
    }

    return { x, y };
}

function getAvailableSide(requested, triggerRect, tooltipRect) {
    const spaces = {
        top: triggerRect.top,
        bottom: window.innerHeight - triggerRect.bottom,
        left: triggerRect.left,
        right: window.innerWidth - triggerRect.right
    };

    const required = {
        top: tooltipRect.height + GAP,
        bottom: tooltipRect.height + GAP,
        left: tooltipRect.width + GAP,
        right: tooltipRect.width + GAP
    };

    if (spaces[requested] >= required[requested])
        return requested;

    const alternatives = ["top", "bottom", "right", "left"];

    return alternatives.find(side => spaces[side] >= required[side])
        || requested;
}


export function position(root, tooltip, requestedSide, alignment) {
    if (!root || !tooltip)
        return;

    // Prevent transitions from affecting measurement or positioning.
    const previousTransition = tooltip.style.transition;
    const previousVisibility = tooltip.style.visibility;
    const previousOpacity = tooltip.style.opacity;
    const previousTransform = tooltip.style.transform;

    tooltip.style.transition = "none";
    tooltip.style.visibility = "hidden";
    tooltip.style.opacity = "0";
    tooltip.style.transform = "none";

    const triggerRect = root.querySelector(".tooltip__trigger")
        ?.getBoundingClientRect() ?? root.getBoundingClientRect();

    const tooltipRect = tooltip.getBoundingClientRect();

    const side = getAvailableSide(
        requestedSide,
        triggerRect,
        tooltipRect
    );

    const result = getPosition(
        side,
        alignment,
        triggerRect,
        tooltipRect
    );

    const x = Math.max(
        VIEWPORT_PADDING,
        Math.min(
            result.x,
            window.innerWidth - tooltipRect.width - VIEWPORT_PADDING
        )
    );

    const y = Math.max(
        VIEWPORT_PADDING,
        Math.min(
            result.y,
            window.innerHeight - tooltipRect.height - VIEWPORT_PADDING
        )
    );

    const triggerCenterX =
        triggerRect.left + triggerRect.width / 2 - x;

    const triggerCenterY =
        triggerRect.top + triggerRect.height / 2 - y;

    const arrowX = Math.max(
        ARROW_PADDING,
        Math.min(triggerCenterX, tooltipRect.width - ARROW_PADDING)
    );

    const arrowY = Math.max(
        ARROW_PADDING,
        Math.min(triggerCenterY, tooltipRect.height - ARROW_PADDING)
    );

    const origins = {
        top: "center bottom",
        bottom: "center top",
        left: "right center",
        right: "left center"
    };

    // Apply all positioning values before restoring visibility.
    tooltip.style.left = `${x}px`;
    tooltip.style.top = `${y}px`;
    tooltip.dataset.placement = side;

    tooltip.style.setProperty("--tooltip-arrow-x", `${arrowX}px`);
    tooltip.style.setProperty("--tooltip-arrow-y", `${arrowY}px`);
    tooltip.style.setProperty("--tooltip-origin", origins[side]);

    // Restore the original inline styles.
    tooltip.style.transform = previousTransform;
    tooltip.style.opacity = previousOpacity;
    tooltip.style.visibility = previousVisibility;
    tooltip.style.transition = previousTransition;
}


export function prepare(root, tooltip, requestedSide, alignment) {
    if (!root || !tooltip)
        return;

    // Keep it hidden while calculating its final coordinates.
    tooltip.dataset.phase = "hidden";

    position(root, tooltip, requestedSide, alignment);

    // Mark it as ready for the entrance animation.
    tooltip.dataset.positioned = "true";
}


export function initialize(root, tooltip, dotNetReference) {
    if (!root || !tooltip || instances.has(root))
        return;

    const handlePointerEnter = () => {
        dotNetReference.invokeMethodAsync("HandlePointerEnterAsync");
    };

    const handlePointerLeave = () => {
        dotNetReference.invokeMethodAsync("HandlePointerLeaveAsync");
    };

    const handleFocusEnter = () => {
        dotNetReference.invokeMethodAsync("HandleFocusEnterAsync");
    };

    const handleFocusLeave = event => {
        // Moving focus between the trigger and tooltip is not leaving
        // the component.
        if (event.relatedTarget && root.contains(event.relatedTarget))
            return;

        // Wait until the browser has updated activeElement.
        queueMicrotask(() => {
            if (root.contains(document.activeElement))
                return;

            dotNetReference.invokeMethodAsync("HandleFocusLeaveAsync");
        });
    };

    const handleKeyDown = event => {
        if (event.key !== "Escape")
            return;

        dotNetReference.invokeMethodAsync("HandleEscapeAsync");
    };

    const handleViewportChange = () => {
        if (tooltip.dataset.phase === "hidden")
            return;

        const side = root.className.match(/tooltip--(top|bottom|left|right)/)?.[1] || "top";
        const alignment = root.className.match(/tooltip--align-(start|center|end)/)?.[1] || "center";

        position(root, tooltip, side, alignment);
    };

    root.addEventListener("pointerenter", handlePointerEnter);
    root.addEventListener("pointerleave", handlePointerLeave);
    root.addEventListener("focusin", handleFocusEnter);
    root.addEventListener("focusout", handleFocusLeave);
    root.addEventListener("keydown", handleKeyDown);

    window.addEventListener("resize", handleViewportChange);
    window.addEventListener("scroll", handleViewportChange, true);

    instances.set(root, {
        handlePointerEnter,
        handlePointerLeave,
        handleFocusEnter,
        handleFocusLeave,
        handleKeyDown,
        handleViewportChange
    });
}

export function dispose(root) {
    if (!root)
        return;

    const listeners = instances.get(root);

    if (!listeners)
        return;

    root.removeEventListener("pointerenter", listeners.handlePointerEnter);
    root.removeEventListener("pointerleave", listeners.handlePointerLeave);
    root.removeEventListener("focusin", listeners.handleFocusEnter);
    root.removeEventListener("focusout", listeners.handleFocusLeave);
    root.removeEventListener("keydown", listeners.handleKeyDown);

    window.removeEventListener("resize", listeners.handleViewportChange);
    window.removeEventListener("scroll", listeners.handleViewportChange, true);

    instances.delete(root);
}
