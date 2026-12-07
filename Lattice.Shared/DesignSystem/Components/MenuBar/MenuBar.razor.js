const instances = new Map();

function getTriggers(root) {
    return Array.from(
        root.querySelectorAll(
            "[data-menu-bar-trigger]:not(:disabled)"
        )
    );
}

function updateTabStops(triggers, active) {
    triggers.forEach(trigger => {
        trigger.tabIndex = trigger === active ? 0 : -1;
    });
}

function handleKeyDown(root, event) {
    const triggers = getTriggers(root);

    if (!triggers.length)
        return;

    const currentIndex = triggers.findIndex(
        trigger => trigger === document.activeElement
    );

    if (event.key === "ArrowRight" ||
        event.key === "ArrowLeft" ||
        event.key === "Home" ||
        event.key === "End") {

        event.preventDefault();

        let nextIndex = currentIndex < 0 ? 0 : currentIndex;

        if (event.key === "ArrowRight") {
            nextIndex = (nextIndex + 1) % triggers.length;
        } else if (event.key === "ArrowLeft") {
            nextIndex =
                (nextIndex - 1 + triggers.length) % triggers.length;
        } else if (event.key === "Home") {
            nextIndex = 0;
        } else if (event.key === "End") {
            nextIndex = triggers.length - 1;
        }

        const nextTrigger = triggers[nextIndex];

        updateTabStops(triggers, nextTrigger);

        nextTrigger.focus();
        return;
    }

    if (event.key === "ArrowDown" &&
        root.dataset.menuOpen !== "true") {

        const currentTrigger =
            currentIndex >= 0
                ? triggers[currentIndex]
                : triggers[0];

        event.preventDefault();
        currentTrigger.click();
    }
}


export function initialize(root) {
    if (instances.has(root))
        return;

    const triggers = getTriggers(root);

    if (triggers.length > 0) {
        const active =
            triggers.find(x => x === document.activeElement) ??
            triggers[0];

        updateTabStops(triggers, active);
    }

    const keyDown = event => handleKeyDown(root, event);

    root.addEventListener("keydown", keyDown);

    const contextMenuBlockers = getTriggers(root).map(trigger => {
        const handler = event => {
            event.preventDefault();
            event.stopImmediatePropagation();
        };

        trigger.addEventListener("contextmenu", handler, true);

        return { trigger, handler };
    });

    instances.set(root, {
        keyDown,
        contextMenuBlockers
    });
}

export function dispose(root) {
    const state = instances.get(root);

    if (!state)
        return;

    state.contextMenuBlockers.forEach(({ trigger, handler }) => {
        trigger.removeEventListener("contextmenu", handler, true);
    });

    root.removeEventListener("keydown", state.keyDown);

    instances.delete(root);
}