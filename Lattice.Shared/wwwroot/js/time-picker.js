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

    const width = popover.offsetWidth;

    const left = Math.min(
        Math.max(margin, triggerRect.left),
        viewportWidth - width - margin
    );

    popover.style.top = `${Math.max(margin, top)}px`;
    popover.style.left = `${left}px`;

    popover.dataset.placement = openUp ? "top" : "bottom";
}

export function attach(trigger, popover) {
    const id = ++nextId;

    const update = () => positionPicker(trigger, popover);

    update();

    window.addEventListener("resize", update);
    window.addEventListener("scroll", update, true);

    activePickers.set(id, update);

    return id;
}

export function detach(id) {
    const update = activePickers.get(id);

    if (!update)
        return;

    window.removeEventListener("resize", update);
    window.removeEventListener("scroll", update, true);

    activePickers.delete(id);
}