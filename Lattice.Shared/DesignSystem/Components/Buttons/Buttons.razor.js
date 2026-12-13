
const buttonListeners = new WeakMap();

export function initialize(button) {
    if (!button || buttonListeners.has(button)) return;

    const handlePointerDown = (event) => {
        if (event.button !== 0 || button.disabled) return;

        createRipple(button, event);
    };

    button.addEventListener("pointerdown", handlePointerDown);

    buttonListeners.set(button, {
        handlePointerDown
    });
}

export function focus(button) {
    button?.focus({ preventScroll: true });
}

// ── Ripple ────────────────────────────────────────────

function createRipple(button, event) {
    const rect = button.getBoundingClientRect();

    const x = event.clientX - rect.left;
    const y = event.clientY - rect.top;

    const maxX = Math.max(x, rect.width - x);
    const maxY = Math.max(y, rect.height - y);

    const diameter = 2 * Math.hypot(maxX, maxY);

    const ripple = document.createElement("span");

    ripple.classList.add("ripple");

    ripple.style.width = `${diameter}px`;
    ripple.style.height = `${diameter}px`;

    ripple.style.left = `${x - diameter / 2}px`;
    ripple.style.top = `${y - diameter / 2}px`;

    button.appendChild(ripple);

    ripple.addEventListener(
        "animationend",
        () => ripple.remove(),
        { once: true }
    );
}

// ── Width animation ───────────────────────────────────

export function captureWidth(button) {
    if (!button) return;
    if (!button || button.classList.contains("button--full-width")) return;

    const width = button.getBoundingClientRect().width;

    button.style.width = `${width}px`;
}

export function animateWidth(button) {
    if (!button) return;

    // Full-width buttons must always follow their container.
    if (button.classList.contains("button--full-width")) {
        button.style.width = "";
        return;
    }

    if (window.matchMedia("(prefers-reduced-motion: reduce)").matches) {
        button.style.width = "";
        return;
    }

    const currentWidth = button.getBoundingClientRect().width;

    button.style.width = "auto";

    const targetWidth = button.getBoundingClientRect().width;

    if (Math.abs(targetWidth - currentWidth) < 1) {
        button.style.width = "";
        return;
    }

    button.style.width = `${currentWidth}px`;

    // Force layout before starting the transition.
    button.offsetWidth;

    let completed = false;

    const cleanup = () => {
        if (completed) return;

        completed = true;
        button.style.width = "";

        button.removeEventListener("transitionend", handleTransitionEnd);
    };

    const handleTransitionEnd = (event) => {
        if (
            event.target === button &&
            event.propertyName === "width"
        ) {
            cleanup();
        }
    };

    button.addEventListener("transitionend", handleTransitionEnd);

    requestAnimationFrame(() => {
        button.style.width = `${targetWidth}px`;
    });

    setTimeout(cleanup, 450);
}

// ── Cleanup ───────────────────────────────────────────

export function dispose(button) {
    if (!button) return;

    const listeners = buttonListeners.get(button);

    if (listeners) {
        button.removeEventListener(
            "pointerdown",
            listeners.handlePointerDown
        );

        buttonListeners.delete(button);
    }

    button.querySelectorAll(".ripple").forEach(r => r.remove());

    button.style.width = "";
}
