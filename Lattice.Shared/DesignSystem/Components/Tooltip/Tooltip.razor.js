
const instances = new WeakMap();

const GAP = 10;
const VIEWPORT_PADDING = 12;
const ARROW_PADDING = 16;
const SPOTLIGHT_PADDING = 8;

const ALTERNATIVE_SIDES = ["top", "bottom", "right", "left"];

function clamp(value, min, max) {
    return Math.min(Math.max(value, min), Math.max(min, max));
}

function getAlignmentPosition(side, alignment, rect, tooltipRect) {
    const horizontal = {
        start: rect.left,
        center: rect.left + (rect.width - tooltipRect.width) / 2,
        end: rect.right - tooltipRect.width
    };

    const vertical = {
        start: rect.top,
        center: rect.top + (rect.height - tooltipRect.height) / 2,
        end: rect.bottom - tooltipRect.height
    };

    switch (side) {
        case "top":
            return {
                x: horizontal[alignment],
                y: rect.top - tooltipRect.height - GAP
            };

        case "bottom":
            return {
                x: horizontal[alignment],
                y: rect.bottom + GAP
            };

        case "left":
            return {
                x: rect.left - tooltipRect.width - GAP,
                y: vertical[alignment]
            };

        case "right":
            return {
                x: rect.right + GAP,
                y: vertical[alignment]
            };

        default:
            return {
                x: horizontal.center,
                y: rect.top - tooltipRect.height - GAP
            };
    }
}

function getAvailableSpace(rect) {
    return {
        top: rect.top,
        bottom: window.innerHeight - rect.bottom,
        left: rect.left,
        right: window.innerWidth - rect.right
    };
}

function getRequiredSpace(side, tooltipRect) {
    return (side === "left" || side === "right")
        ? tooltipRect.width + GAP
        : tooltipRect.height + GAP;
}

function hasEnoughSpace(side, spaces, tooltipRect) {
    return spaces[side] >= getRequiredSpace(side, tooltipRect);
}

function getAvailableSide(requestedSide, rect, tooltipRect, currentSide = null) {
    const spaces = getAvailableSpace(rect);

    // Keep the current placement when it still fits.
    // This prevents unnecessary placement changes during scrolling.
    if (currentSide && hasEnoughSpace(currentSide, spaces, tooltipRect))
        return currentSide;

    if (hasEnoughSpace(requestedSide, spaces, tooltipRect))
        return requestedSide;

    const alternative = ALTERNATIVE_SIDES.find(side =>
        hasEnoughSpace(side, spaces, tooltipRect)
    );

    if (alternative)
        return alternative;

    // No side fits completely. Use the side with the most available space.
    return ALTERNATIVE_SIDES.reduce((best, side) =>
        spaces[side] > spaces[best] ? side : best
    );
}

function getTransformOrigin(side) {
    const origins = {
        top: "center bottom",
        bottom: "center top",
        left: "right center",
        right: "left center"
    };

    return origins[side] ?? origins.top;
}

function getTooltipRect(tooltip) {
    const previous = {
        transition: tooltip.style.transition,
        transform: tooltip.style.transform
    };

    // Measure the untransformed tooltip so entrance/exit scaling
    // does not affect its calculated position.
    tooltip.style.transition = "none";
    tooltip.style.transform = "none";

    const rect = tooltip.getBoundingClientRect();

    tooltip.style.transform = previous.transform;
    tooltip.style.transition = previous.transition;

    return {
        width: rect.width,
        height: rect.height
    };
}

function getArrowCoordinates(anchorRect, tooltipRect, x, y) {
    const anchorCenterX = anchorRect.left + anchorRect.width / 2;
    const anchorCenterY = anchorRect.top + anchorRect.height / 2;

    return {
        x: clamp(
            anchorCenterX - x,
            ARROW_PADDING,
            tooltipRect.width - ARROW_PADDING
        ),
        y: clamp(
            anchorCenterY - y,
            ARROW_PADDING,
            tooltipRect.height - ARROW_PADDING
        )
    };
}

function positionAgainstRect(
    tooltip,
    anchorRect,
    requestedSide,
    alignment,
    currentSide = null
) {
    if (!tooltip || !anchorRect)
        return null;

    const tooltipRect = getTooltipRect(tooltip);

    const side = getAvailableSide(
        requestedSide,
        anchorRect,
        tooltipRect,
        currentSide
    );

    const result = getAlignmentPosition(
        side,
        alignment,
        anchorRect,
        tooltipRect
    );

    const x = clamp(
        result.x,
        VIEWPORT_PADDING,
        window.innerWidth - tooltipRect.width - VIEWPORT_PADDING
    );

    const y = clamp(
        result.y,
        VIEWPORT_PADDING,
        window.innerHeight - tooltipRect.height - VIEWPORT_PADDING
    );

    const arrow = getArrowCoordinates(
        anchorRect,
        tooltipRect,
        x,
        y
    );

    // Apply coordinates before restoring the CSS transition.
    tooltip.style.left = `${x}px`;
    tooltip.style.top = `${y}px`;

    tooltip.dataset.placement = side;

    tooltip.style.setProperty("--tooltip-arrow-x", `${arrow.x}px`);
    tooltip.style.setProperty("--tooltip-arrow-y", `${arrow.y}px`);
    tooltip.style.setProperty("--tooltip-origin", getTransformOrigin(side));

    return side;
}

function getTriggerElement(root) {
    return root.querySelector(".tooltip__trigger") ?? root;
}

function getAnchorRect(root, state) {
    if (state.mode === "guide" && state.targetElement?.isConnected)
        return state.targetElement.getBoundingClientRect();

    return getTriggerElement(root).getBoundingClientRect();
}

function position(root, tooltip, requestedSide, alignment, state = null) {
    if (!root || !tooltip)
        return;

    const anchorRect = state
        ? getAnchorRect(root, state)
        : getTriggerElement(root).getBoundingClientRect();

    const currentSide = tooltip.dataset.placement || null;

    const side = positionAgainstRect(
        tooltip,
        anchorRect,
        requestedSide,
        alignment,
        currentSide
    );

    if (state)
        state.side = side;
}

function prepare(root, tooltip, requestedSide, alignment) {
    if (!root || !tooltip)
        return;

    tooltip.dataset.phase = "hidden";
    tooltip.dataset.positioned = "false";

    const instance = instances.get(root);

    if (instance) {
        instance.mode = "hint";
        instance.requestedSide = requestedSide;
        instance.alignment = alignment;
        instance.targetElement = null;
    }

    position(root, tooltip, requestedSide, alignment, instance);

    tooltip.dataset.positioned = "true";
}

async function prepareGuide(
    root,
    tooltip,
    spotlight,
    targetSelector,
    requestedSide,
    alignment
) {
    if (!root || !tooltip)
        return;

    tooltip.dataset.phase = "hidden";
    tooltip.dataset.positioned = "false";

    const instance = instances.get(root);
    instance.spotlight = spotlight;
    if (!instance)
        return;

    let target;

    try {
        target = document.querySelector(targetSelector);
    } catch {
        target = null;
    }

    if (!target) {
        if (spotlight)
            spotlight.dataset.visible = "false";

        instance.mode = "guide";
        instance.targetElement = null;
        instance.requestedSide = requestedSide;
        instance.alignment = alignment;

        position(root, tooltip, requestedSide, alignment, instance);

        tooltip.dataset.positioned = "true";
        return;
    }

    // Bring the target into view before measuring it.
    target.scrollIntoView({
        behavior: "auto",
        block: "center",
        inline: "nearest"
    });

    // Wait for layout to settle after scrolling.
    await new Promise(resolve => requestAnimationFrame(resolve));

    instance.mode = "guide";
    instance.targetElement = target;
    instance.requestedSide = requestedSide;
    instance.alignment = alignment;

    updateSpotlight(spotlight, target);

    position(root, tooltip, requestedSide, alignment, instance);

    tooltip.dataset.positioned = "true";
}

function updateSpotlight(spotlight, target) {
    if (!spotlight || !target?.isConnected)
        return;

    const rect = target.getBoundingClientRect();
    const computedStyle = getComputedStyle(target);

    const x = rect.left - SPOTLIGHT_PADDING;
    const y = rect.top - SPOTLIGHT_PADDING;
    const width = rect.width + SPOTLIGHT_PADDING * 2;
    const height = rect.height + SPOTLIGHT_PADDING * 2;

    spotlight.style.left = `${x}px`;
    spotlight.style.top = `${y}px`;
    spotlight.style.width = `${width}px`;
    spotlight.style.height = `${height}px`;

    // Match the target's shape where possible.
    spotlight.style.borderRadius = computedStyle.borderRadius;

    spotlight.dataset.visible = "true";
}

function reposition(root, tooltip, state) {
    if (!root || !tooltip || !state)
        return;

    if (tooltip.dataset.phase === "hidden")
        return;

    if (state.mode === "guide") {
        if (!state.targetElement?.isConnected)
            return;

        updateSpotlight(state.spotlight, state.targetElement);
    }

    position(
        root,
        tooltip,
        state.requestedSide,
        state.alignment,
        state
    );
}

function initialize(root, tooltip, dotNetReference) {
    if (!root || !tooltip || instances.has(root))
        return;

    const state = {
        mode: "hint",
        requestedSide: "top",
        alignment: "center",
        side: null,
        targetElement: null,
        spotlight: null,
        dotNetReference,
        resizeObserver: null
    };

    const invoke = method => {
        if (!state.dotNetReference)
            return;

        state.dotNetReference
            .invokeMethodAsync(method)
            .catch(() => {
                // The Blazor component may already have been disposed.
            });
    };

    const handlePointerEnter = () => {
        invoke("HandlePointerEnterAsync");
    };

    const handlePointerLeave = () => {
        invoke("HandlePointerLeaveAsync");
    };

    const handleFocusEnter = () => {
        invoke("HandleFocusEnterAsync");
    };

    const handleFocusLeave = event => {
        // Moving focus between the trigger and tooltip is not leaving
        // the component.
        if (event.relatedTarget && root.contains(event.relatedTarget))
            return;

        queueMicrotask(() => {
            if (root.contains(document.activeElement))
                return;

            invoke("HandleFocusLeaveAsync");
        });
    };

    const handleKeyDown = event => {
        if (event.key !== "Escape")
            return;

        invoke("HandleEscapeAsync");
    };

    const handleViewportChange = () => {
        reposition(root, tooltip, state);
    };

    state.handlePointerEnter = handlePointerEnter;
    state.handlePointerLeave = handlePointerLeave;
    state.handleFocusEnter = handleFocusEnter;
    state.handleFocusLeave = handleFocusLeave;
    state.handleKeyDown = handleKeyDown;
    state.handleViewportChange = handleViewportChange;

    root.addEventListener("pointerenter", handlePointerEnter);
    root.addEventListener("pointerleave", handlePointerLeave);
    root.addEventListener("focusin", handleFocusEnter);
    root.addEventListener("focusout", handleFocusLeave);
    root.addEventListener("keydown", handleKeyDown);

    window.addEventListener("resize", handleViewportChange);
    window.addEventListener("scroll", handleViewportChange, true);

    if ("ResizeObserver" in window) {
        state.resizeObserver = new ResizeObserver(handleViewportChange);
        state.resizeObserver.observe(root);
        state.resizeObserver.observe(tooltip);
    }

    instances.set(root, state);
}

function dispose(root) {
    if (!root)
        return;

    const state = instances.get(root);

    if (!state)
        return;

    root.removeEventListener("pointerenter", state.handlePointerEnter);
    root.removeEventListener("pointerleave", state.handlePointerLeave);
    root.removeEventListener("focusin", state.handleFocusEnter);
    root.removeEventListener("focusout", state.handleFocusLeave);
    root.removeEventListener("keydown", state.handleKeyDown);

    window.removeEventListener("resize", state.handleViewportChange);
    window.removeEventListener("scroll", state.handleViewportChange, true);

    state.resizeObserver?.disconnect();

    state.dotNetReference = null;
    state.targetElement = null;
    state.spotlight = null;

    instances.delete(root);
}

export {
    initialize,
    prepare,
    prepareGuide,
    dispose
};
