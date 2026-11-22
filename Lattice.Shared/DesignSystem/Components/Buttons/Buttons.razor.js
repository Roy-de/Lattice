
const buttonListeners = new WeakMap();

export function initialize(button) {
    if (!button || buttonListeners.has(button)) {
        return;
    }

    const handlePointerDown = (event) => {
        // Only respond to the primary pointer button.
        if (event.button !== 0 || button.disabled) {
            return;
        }

        createRipple(button, event);
    };

    const handlePointerEnter = (event) => {
        const rect = button.getBoundingClientRect();

        const x = event.clientX - rect.left;
        const y = event.clientY - rect.top;

        button.style.setProperty("--hover-x", `${x}px`);
        button.style.setProperty("--hover-y", `${y}px`);
    };

    button.addEventListener("pointerdown", handlePointerDown);
    button.addEventListener("pointerenter", handlePointerEnter);

    buttonListeners.set(button, {
        handlePointerDown,
        handlePointerEnter
    });
}

function createRipple(button, event) {
    const rect = button.getBoundingClientRect();

    const x = event.clientX - rect.left;
    const y = event.clientY - rect.top;

    // Find the farthest corner from the pointer.
    const maxX = Math.max(x, rect.width - x);
    const maxY = Math.max(y, rect.height - y);

    // Calculate a diameter large enough to cover the button.
    const diameter = 2 * Math.hypot(maxX, maxY);

    const ripple = document.createElement("span");

    ripple.classList.add("ripple");

    ripple.style.width = `${diameter}px`;
    ripple.style.height = `${diameter}px`;

    ripple.style.left = `${x - diameter / 2}px`;
    ripple.style.top = `${y - diameter / 2}px`;

    button.appendChild(ripple);

    ripple.addEventListener("animationend", () => {
        ripple.remove();
    }, { once: true });
}

export function dispose(button) {
    if (!button) {
        return;
    }

    const listeners = buttonListeners.get(button);

    if (listeners) {
        button.removeEventListener(
            "pointerdown",
            listeners.handlePointerDown
        );

        button.removeEventListener(
            "pointerenter",
            listeners.handlePointerEnter
        );

        buttonListeners.delete(button);
    }
    

    // Remove any ripple animations still running.
    button.querySelectorAll(".ripple").forEach(ripple => {
        ripple.remove();
    });
}
export function captureWidth(button) {
    if (!button) {
        return;
    }

    const width = button.getBoundingClientRect().width;

    button.style.width = `${width}px`;
}

export function animateWidth(button) {
    if (!button) {
        return;
    }

    const currentWidth = button.getBoundingClientRect().width;

    // Temporarily allow the button to assume its natural width.
    button.style.width = "auto";

    const targetWidth = button.getBoundingClientRect().width;

    // Restore its original width.
    button.style.width = `${currentWidth}px`;

    // Force the browser to register the starting width.
    button.offsetWidth;

    requestAnimationFrame(() => {
        button.style.width = `${targetWidth}px`;
    });

    const handleTransitionEnd = (event) => {
        if (event.propertyName !== "width") {
            return;
        }

        button.style.width = "";

        button.removeEventListener(
            "transitionend",
            handleTransitionEnd
        );
    };

    button.addEventListener("transitionend", handleTransitionEnd);
}