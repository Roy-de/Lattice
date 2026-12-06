
const activePickers = new Map();
let nextId = 0;

function positionPicker(trigger, popover) {
    const margin = 8;
    const gap = 6;

    const viewportHeight = window.innerHeight;
    const viewportWidth = window.innerWidth;
    const triggerRect = trigger.getBoundingClientRect();

    const availableBelow =
        viewportHeight - triggerRect.bottom - gap - margin;

    const availableAbove =
        triggerRect.top - gap - margin;

    const naturalHeight = popover.scrollHeight;

    const openUp =
        availableBelow < Math.min(naturalHeight, 240) &&
        availableAbove > availableBelow;

    const availableHeight = Math.max(
        100,
        openUp ? availableAbove : availableBelow
    );

    popover.style.maxHeight = `${availableHeight}px`;

    const actualHeight = Math.min(naturalHeight, availableHeight);

    const top = openUp
        ? triggerRect.top - gap - actualHeight
        : triggerRect.bottom + gap;

    popover.style.maxWidth = `${viewportWidth - margin * 2}px`;

    const width = popover.offsetWidth;

    const left = Math.max(
        margin,
        Math.min(triggerRect.left, viewportWidth - width - margin)
    );

    popover.style.top = `${Math.max(margin, top)}px`;
    popover.style.left = `${left}px`;

    popover.dataset.placement = openUp ? "top" : "bottom";
}

export function attach(trigger, popover, dotNetReference) {
    if (!(trigger instanceof HTMLElement) ||
        !(popover instanceof HTMLElement)) {
        throw new Error("TimePicker: Invalid trigger or popover reference.");
    }

    const id = ++nextId;

    const update = () => {
        if (trigger.isConnected && popover.isConnected) {
            positionPicker(trigger, popover);
        }
    };

    const handlePointerDown = (event) => {
        const target = event.target;

        const clickedTrigger = trigger.contains(target);
        const clickedPopover = popover.contains(target);

        if (!clickedTrigger && !clickedPopover) {
            dotNetReference.invokeMethodAsync("HandleOutsideClick");
        }
    };

    const handleKeyDown = (event) => {
        if (event.key === "Escape") {
            event.preventDefault();
            dotNetReference.invokeMethodAsync("HandleEscape");
        }
    };

    update();

    document.addEventListener("pointerdown", handlePointerDown, true);
    document.addEventListener("keydown", handleKeyDown);
    window.addEventListener("resize", update);
    window.addEventListener("scroll", update, true);

    activePickers.set(id, {
        update,
        handlePointerDown,
        handleKeyDown
    });

    return id;
}

export function detach(id) {
    const registration = activePickers.get(id);

    if (!registration) return;

    document.removeEventListener(
        "pointerdown",
        registration.handlePointerDown,
        true
    );

    document.removeEventListener(
        "keydown",
        registration.handleKeyDown
    );

    window.removeEventListener("resize", registration.update);
    window.removeEventListener("scroll", registration.update, true);

    activePickers.delete(id);
}
