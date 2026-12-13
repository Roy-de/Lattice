
const instances = new WeakMap();

function updateIndicator(group) {
    const indicator = group.querySelector(
        ":scope > .button-group__selection-indicator"
    );

    if (!indicator) return;

    const selected = group.querySelector(
        ":scope > .button--group-selected"
    );

    if (!selected) {
        indicator.dataset.visible = "false";
        return;
    }

    const groupRect = group.getBoundingClientRect();
    const buttonRect = selected.getBoundingClientRect();
    const buttonStyle = getComputedStyle(selected);

    // Position and dimensions.
    indicator.style.width = `${buttonRect.width}px`;
    indicator.style.height = `${buttonRect.height}px`;

    indicator.style.transform =
        `translate3d(
            ${buttonRect.left - groupRect.left}px,
            ${buttonRect.top - groupRect.top}px,
            0
        )`;

    // Copy the selected button's visual surface.
    indicator.style.setProperty(
        "--indicator-background",
        buttonStyle.getPropertyValue("--button-background").trim()
    );

    indicator.style.setProperty(
        "--indicator-border",
        buttonStyle.getPropertyValue("--button-border").trim()
    );

    indicator.style.borderRadius = buttonStyle.borderRadius;

    // Preserve the selected button's gradient when applicable.
    const gradient = getComputedStyle(selected, "::after");

    if (selected.dataset.gradient === "true") {
        indicator.style.backgroundImage = gradient.backgroundImage;
    } else {
        indicator.style.backgroundImage = "none";
    }

    indicator.dataset.visible = "true";
}

export function initialize(group) {
    if (!group || instances.has(group)) return;

    let frame = null;

    const scheduleUpdate = () => {
        if (frame !== null) {
            cancelAnimationFrame(frame);
        }

        frame = requestAnimationFrame(() => {
            frame = null;
            updateIndicator(group);
        });
    };

    const resizeObserver = new ResizeObserver(scheduleUpdate);

    const observeButtons = () => {
        resizeObserver.observe(group);

        group.querySelectorAll(".button").forEach(button => {
            resizeObserver.observe(button);
        });
    };

    const mutationObserver = new MutationObserver(() => {
        observeButtons();
        scheduleUpdate();
    });

    mutationObserver.observe(group, {
        subtree: true,
        childList: true,
        attributes: true,
        attributeFilter: ["class", "data-gradient"]
    });

    observeButtons();
    updateIndicator(group);

    instances.set(group, {
        resizeObserver,
        mutationObserver,
        getFrame: () => frame
    });
}

export function updateSelection(group) {
    if (group) {
        updateIndicator(group);
    }
}

export function dispose(group) {
    const instance = instances.get(group);

    if (!instance) return;

    instance.resizeObserver.disconnect();
    instance.mutationObserver.disconnect();

    const frame = instance.getFrame();

    if (frame !== null) {
        cancelAnimationFrame(frame);
    }

    instances.delete(group);
}
