const activeMenus = new Map();

let nextId = 0;

const VIEWPORT_MARGIN = 8;
const MENU_GAP = 6;

function getFocusableItems(menu) {
    return Array.from(
        menu.querySelectorAll(
            '[role="menuitem"], [role="menuitemcheckbox"], [role="menuitemradio"]'
        )
    ).filter(item => {
        return !item.hasAttribute("disabled") &&
            item.getAttribute("aria-disabled") !== "true" &&
            item.tabIndex !== -1;
    });
}

function focusFirst(menu) {
    const items = getFocusableItems(menu);

    if (items.length > 0) {
        items[0].focus();
    } else {
        menu.focus();
    }
}

function focusLast(menu) {
    const items = getFocusableItems(menu);

    if (items.length > 0) {
        items[items.length - 1].focus();
    } else {
        menu.focus();
    }
}

function handleMenuKeyDown(event, state) {
    const { menu, dotNetReference } = state;

    if (!menu) return;

    const items = getFocusableItems(menu);
    const currentIndex = items.indexOf(document.activeElement);

    switch (event.key) {
        case "ArrowDown": {
            event.preventDefault();

            const nextIndex = currentIndex < 0
                ? 0
                : (currentIndex + 1) % items.length;

            if (items.length > 0) {
                items[nextIndex].focus();
            }

            break;
        }

        case "ArrowUp": {
            event.preventDefault();

            const previousIndex = currentIndex < 0
                ? items.length - 1
                : (currentIndex - 1 + items.length) % items.length;

            if (items.length > 0) {
                items[previousIndex].focus();
            }

            break;
        }

        case "Home":
            event.preventDefault();
            focusFirst(menu);
            break;

        case "End":
            event.preventDefault();
            focusLast(menu);
            break;

        case "Escape":
            event.preventDefault();
            event.stopPropagation();

            dotNetReference.invokeMethodAsync(
                "HandleCloseFromJs",
                true
            );

            break;

        case "Tab":
            dotNetReference.invokeMethodAsync(
                "HandleCloseFromJs",
                false
            );

            break;
    }
}

function handleOutsidePointerDown(event, state) {
    if (!state.isOpen) return;

    const target = event.target;

    if (
        state.root.contains(target) ||
        (state.menu && state.menu.contains(target))
    ) {
        return;
    }

    state.dotNetReference.invokeMethodAsync(
        "HandleCloseFromJs",
        false
    );
}

function handleContextMenu(event, state) {
    if (state.disabled) return;

    event.preventDefault();

    state.dotNetReference.invokeMethodAsync(
        "HandleContextMenu",
        event.clientX,
        event.clientY
    );
}

function handleMenuClick(event, state) {
    if (!state.closeOnSelect) return;

    const item = event.target.closest(
        '[role="menuitem"], [role="menuitemcheckbox"], [role="menuitemradio"]'
    );

    if (!item || !state.menu.contains(item)) return;

    if (
        item.hasAttribute("disabled") ||
        item.getAttribute("aria-disabled") === "true"
    ) {
        return;
    }

    state.dotNetReference.invokeMethodAsync(
        "HandleCloseFromJs",
        false
    );
}

function getAlignedLeft(anchor, menuWidth, alignment) {
    switch (alignment) {
        case "center":
            return anchor.left + (anchor.width - menuWidth) / 2;

        case "end":
            return anchor.right - menuWidth;

        default:
            return anchor.left;
    }
}

function calculatePosition(state) {
    const { menu, position, alignment } = state;

    if (!menu) return;

    const rect = menu.getBoundingClientRect();

    const menuWidth = rect.width;
    const menuHeight = rect.height;

    let left;
    let top;

    if (state.openedByContext) {
        left = state.contextX ?? 0;
        top = state.contextY ?? 0;

        // Context menus originate at the pointer.
        // Keep the menu inside the viewport.
        left = Math.min(
            left,
            window.innerWidth - menuWidth - VIEWPORT_MARGIN
        );

        top = Math.min(
            top,
            window.innerHeight - menuHeight - VIEWPORT_MARGIN
        );
    } else {
        const anchor = state.trigger?.getBoundingClientRect();

        if (!anchor) return;

        let resolvedPosition = position;

        const available = {
            top: anchor.top,
            bottom: window.innerHeight - anchor.bottom,
            left: anchor.left,
            right: window.innerWidth - anchor.right
        };

        if (resolvedPosition === "auto") {
            resolvedPosition =
                available.bottom >= menuHeight + MENU_GAP
                    ? "bottom"
                    : available.top >= menuHeight + MENU_GAP
                        ? "top"
                        : available.right >= menuWidth + MENU_GAP
                            ? "right"
                            : "left";
        }

        if (
            resolvedPosition === "bottom" &&
            available.bottom < menuHeight + MENU_GAP &&
            available.top > available.bottom
        ) {
            resolvedPosition = "top";
        } else if (
            resolvedPosition === "top" &&
            available.top < menuHeight + MENU_GAP &&
            available.bottom > available.top
        ) {
            resolvedPosition = "bottom";
        } else if (
            resolvedPosition === "right" &&
            available.right < menuWidth + MENU_GAP &&
            available.left > available.right
        ) {
            resolvedPosition = "left";
        } else if (
            resolvedPosition === "left" &&
            available.left < menuWidth + MENU_GAP &&
            available.right > available.left
        ) {
            resolvedPosition = "right";
        }

        switch (resolvedPosition) {
            case "top":
                left = getAlignedLeft(anchor, menuWidth, alignment);
                top = anchor.top - menuHeight - MENU_GAP;
                break;

            case "left":
                left = anchor.left - menuWidth - MENU_GAP;
                top = anchor.top;
                break;

            case "right":
                left = anchor.right + MENU_GAP;
                top = anchor.top;
                break;

            default:
                left = getAlignedLeft(anchor, menuWidth, alignment);
                top = anchor.bottom + MENU_GAP;
                break;
        }
    }

    // Final viewport clamping.
    left = Math.max(
        VIEWPORT_MARGIN,
        Math.min(left, window.innerWidth - menuWidth - VIEWPORT_MARGIN)
    );

    top = Math.max(
        VIEWPORT_MARGIN,
        Math.min(top, window.innerHeight - menuHeight - VIEWPORT_MARGIN)
    );

    menu.style.left = `${left}px`;
    menu.style.top = `${top}px`;
    menu.style.visibility = "visible";
}

function attachListeners(state) {
    state.contextTarget?.addEventListener(
        "contextmenu",
        state.contextMenuHandler
    );

    state.menu?.addEventListener(
        "keydown",
        state.menuKeyHandler
    );

    state.menu?.addEventListener(
        "click",
        state.menuClickHandler
    );

    if (state.isOpen) {
        document.addEventListener(
            "pointerdown",
            state.outsidePointerHandler,
            true
        );
    }
}

function detachListeners(state) {
    state.contextTarget?.removeEventListener(
        "contextmenu",
        state.contextMenuHandler
    );

    state.menu?.removeEventListener(
        "keydown",
        state.menuKeyHandler
    );

    state.menu?.removeEventListener(
        "click",
        state.menuClickHandler
    );

    document.removeEventListener(
        "pointerdown",
        state.outsidePointerHandler,
        true
    );

    window.removeEventListener(
        "resize",
        state.positionHandler
    );

    window.removeEventListener(
        "scroll",
        state.positionHandler,
        true
    );
}

export function attach(root, trigger, contextTarget, dotNetReference) {
    const id = ++nextId;

    const state = {
        id,
        root,
        trigger,
        contextTarget,
        menu: null,
        dotNetReference,

        isOpen: false,
        disabled: false,
        closeOnSelect: true,

        position: "auto",
        alignment: "start",

        openedByContext: false,
        contextX: null,
        contextY: null,

        contextMenuHandler: null,
        menuKeyHandler: null,
        menuClickHandler: null,
        outsidePointerHandler: null,
        positionHandler: null
    };

    state.contextMenuHandler = event =>
        handleContextMenu(event, state);

    state.menuKeyHandler = event =>
        handleMenuKeyDown(event, state);

    state.menuClickHandler = event =>
        handleMenuClick(event, state);

    state.outsidePointerHandler = event =>
        handleOutsidePointerDown(event, state);

    state.positionHandler = () => {
        if (state.isOpen) {
            calculatePosition(state);
        }
    };

    attachListeners(state);

    activeMenus.set(id, state);

    return id;
}

export function update(
    id,
    isOpen,
    menu,
    position,
    alignment,
    openedByContext,
    contextX,
    contextY,
    closeOnSelect,
    restoreFocus,
    disabled
) {
    const state = activeMenus.get(id);

    if (!state) return;

    state.disabled = disabled;

    const wasOpen = state.isOpen;
    const previousMenu = state.menu;

    state.isOpen = isOpen;
    state.menu = menu;
    state.position = position;
    state.alignment = alignment;
    state.openedByContext = openedByContext;
    state.contextX = contextX;
    state.contextY = contextY;
    state.closeOnSelect = closeOnSelect;

    if (previousMenu !== menu) {
        previousMenu?.removeEventListener(
            "keydown",
            state.menuKeyHandler
        );

        previousMenu?.removeEventListener(
            "click",
            state.menuClickHandler
        );

        menu?.addEventListener(
            "keydown",
            state.menuKeyHandler
        );

        menu?.addEventListener(
            "click",
            state.menuClickHandler
        );
    }

    if (isOpen) {
        document.addEventListener(
            "pointerdown",
            state.outsidePointerHandler,
            true
        );

        window.addEventListener(
            "resize",
            state.positionHandler
        );

        window.addEventListener(
            "scroll",
            state.positionHandler,
            true
        );

        if (menu) {
            menu.style.visibility = "hidden";

            calculatePosition(state);

            if (!wasOpen || previousMenu !== menu) {
                requestAnimationFrame(() => {
                    if (state.isOpen && state.menu === menu) {
                        focusFirst(menu);
                    }
                });
            }
        }
    } else {
        document.removeEventListener(
            "pointerdown",
            state.outsidePointerHandler,
            true
        );

        window.removeEventListener(
            "resize",
            state.positionHandler
        );

        window.removeEventListener(
            "scroll",
            state.positionHandler,
            true
        );

        if (restoreFocus && state.trigger) {
            requestAnimationFrame(() => {
                const focusable = state.trigger.querySelector(
                    "button:not(:disabled), a[href], [tabindex='0']"
                );

                if (focusable) {
                    focusable.focus();
                } else {
                    state.trigger.focus();
                }
            });
        }
    }
}

export function detach(id) {
    const state = activeMenus.get(id);

    if (!state) return;

    detachListeners(state);

    activeMenus.delete(id);
}