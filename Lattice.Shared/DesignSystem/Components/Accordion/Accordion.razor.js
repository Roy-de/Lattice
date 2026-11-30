
const activeAnimations = new WeakMap();

function getPanels(root) {
    return root.querySelectorAll("[data-accordion-panel]");
}

function isReducedMotion() {
    return window.matchMedia(
        "(prefers-reduced-motion: reduce)"
    ).matches;
}

function cancelAnimation(panel) {
    const animation = activeAnimations.get(panel);

    if (animation) {
        animation.cancel();
        activeAnimations.delete(panel);
    }
}

function setPanelState(panel, expanded) {
    panel.style.height = expanded ? "auto" : "0px";
}

function animatePanel(panel, expanded, duration, animate) {
    cancelAnimation(panel);

    const currentHeight =
        panel.getBoundingClientRect().height;

    const targetHeight =
        expanded ? panel.scrollHeight : 0;

    if (!animate || duration <= 0 || isReducedMotion()) {
        setPanelState(panel, expanded);
        return;
    }

    // Start from the currently rendered height.
    panel.style.height = `${currentHeight}px`;

    // Force layout before starting the animation.
    panel.offsetHeight;

    const easing =
        getComputedStyle(panel.parentElement)
            .getPropertyValue("--motion-easing-standard")
            .trim() || "ease";

    const animation = panel.animate(
        [
            { height: `${currentHeight}px` },
            { height: `${targetHeight}px` }
        ],
        {
            duration,
            easing,
            fill: "forwards"
        }
    );

    activeAnimations.set(panel, animation);

    animation.onfinish = () => {
        if (activeAnimations.get(panel) !== animation)
            return;

        setPanelState(panel, expanded);

        activeAnimations.delete(panel);
    };

    animation.oncancel = () => {
        if (activeAnimations.get(panel) === animation)
            activeAnimations.delete(panel);
    };
}

export function initialize(root, duration) {
    if (!root)
        return;

    getPanels(root).forEach(panel => {
        const expanded =
            panel.dataset.expanded === "true";

        // Initial rendering must not animate.
        setPanelState(panel, expanded);
    });
}

export function update(root, duration, animate = true) {
    if (!root)
        return;

    getPanels(root).forEach(panel => {
        const expanded =
            panel.dataset.expanded === "true";

        animatePanel(
            panel,
            expanded,
            duration,
            animate
        );
    });
}

export function dispose(root) {
    if (!root)
        return;

    getPanels(root).forEach(panel => {
        cancelAnimation(panel);
        panel.style.height = "";
    });
}
