
const playground = document.getElementById("playground");
const target = document.getElementById("contextTarget");
const menu = document.getElementById("contextMenu");

const openButton = document.getElementById("openMenuButton");
const themeButton = document.getElementById("themeButton");
const themeSwitch = document.getElementById("themeSwitch");

let isOpen = false;
let activeTheme = "light";

/* =========================================================
   ICON REGISTRY
   Lightweight inline SVG icons; no external dependency.
   ========================================================= */

const icons = {
    "sun": `<circle cx="12" cy="12" r="4"/>
            <path d="M12 2v2m0 16v2M4.93 4.93l1.42 1.42m11.3 11.3 1.42 1.42M2 12h2m16 0h2M4.93 19.07l1.42-1.42m11.3-11.3 1.42-1.42"/>`,

    "moon": `<path d="M20.9 13A9 9 0 0 1 11 3.1 9 9 0 1 0 20.9 13Z"/>`,

    "user-round": `<circle cx="12" cy="8" r="5"/>
                   <path d="M20 21a8 8 0 0 0-16 0"/>`,

    "badge-check": `<path d="M12 3l2.2 1.2 2.5-.2 1.2 2.2 2.2 1.2-.2 2.5L21 12l-1.1 2.2.2 2.5-2.2 1.2-1.2 2.2-2.5-.2L12 21l-2.2-1.1-2.5.2-1.2-2.2-2.2-1.2.2-2.5L3 12l1.1-2.2-.2-2.5 2.2-1.2 1.2-2.2 2.5.2L12 3Z"/>
                   <path d="m9 12 2 2 4-4"/>`,

    "folder": `<path d="M3 7a2 2 0 0 1 2-2h5l2 2h7a2 2 0 0 1 2 2v9a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2Z"/>
               <path d="M3 9h18"/>`,

    "users-round": `<path d="M16 21v-2a4 4 0 0 0-4-4H8a4 4 0 0 0-4 4v2"/>
                    <circle cx="10" cy="7" r="4"/>
                    <path d="M20 21v-2a4 4 0 0 0-3-3.87M16 3.13a4 4 0 0 1 0 7.75"/>`,

    "bell": `<path d="M18 8a6 6 0 0 0-12 0c0 7-3 7-3 9h18c0-2-3-2-3-9"/>
             <path d="M10 21h4"/>`,

    "settings-2": `<path d="M20 7h-9m-4 0H4m16 10h-5m-4 0H4"/>
                   <circle cx="7" cy="7" r="3"/>
                   <circle cx="14" cy="17" r="3"/>`,

    "headset": `<path d="M3 14v-3a9 9 0 0 1 18 0v3"/>
                <path d="M5 14h2a2 2 0 0 1 2 2v3a2 2 0 0 1-2 2H6a3 3 0 0 1-3-3v-1a3 3 0 0 1 2-3Zm14 0h-2a2 2 0 0 0-2 2v3a2 2 0 0 0 2 2h1a3 3 0 0 0 3-3v-1a3 3 0 0 0-2-3Z"/>`,

    "log-out": `<path d="M9 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h4"/>
                <path d="m16 17 5-5-5-5"/>
                <path d="M21 12H9"/>`,

    "ellipsis": `<circle cx="5" cy="12" r="1"/>
                 <circle cx="12" cy="12" r="1"/>
                 <circle cx="19" cy="12" r="1"/>`,

    "mouse-pointer-2": `<path d="m5 3 14 9-7 1-4 7Z"/>`
};

function renderIcons() {
    document.querySelectorAll("[data-icon]").forEach(element => {
        const name = element.dataset.icon;
        const paths = icons[name];

        if (!paths) return;

        element.innerHTML = `
            <svg
                xmlns="http://www.w3.org/2000/svg"
                width="24"
                height="24"
                viewBox="0 0 24 24"
                fill="none"
                stroke="currentColor"
                stroke-width="1.8"
                stroke-linecap="round"
                stroke-linejoin="round"
                aria-hidden="true">
                ${paths}
            </svg>
        `;
    });
}


/* =========================================================
   POSITIONING
   ========================================================= */

function positionMenu(x, y) {
    const padding = 12;
    const menuWidth = menu.offsetWidth;
    const menuHeight = menu.offsetHeight;

    let left = x;
    let top = y;

    if (left + menuWidth > window.innerWidth - padding) {
        left = window.innerWidth - menuWidth - padding;
    }

    if (top + menuHeight > window.innerHeight - padding) {
        top = window.innerHeight - menuHeight - padding;
    }

    left = Math.max(padding, left);
    top = Math.max(padding, top);

    menu.style.left = `${left}px`;
    menu.style.top = `${top}px`;
}


/* =========================================================
   OPEN / CLOSE
   ========================================================= */

function openMenu(x, y) {
    menu.classList.add("is-open");
    menu.setAttribute("aria-hidden", "false");

    isOpen = true;

    // Measure after making the menu visible.
    positionMenu(x, y);
}

function closeMenu() {
    if (!isOpen) return;

    menu.classList.remove("is-open");
    menu.setAttribute("aria-hidden", "true");

    isOpen = false;
}

target.addEventListener("contextmenu", event => {
    event.preventDefault();

    openMenu(event.clientX, event.clientY);
});

openButton.addEventListener("click", () => {
    const rect = openButton.getBoundingClientRect();

    openMenu(rect.left, rect.bottom + 8);
});

document.addEventListener("pointerdown", event => {
    if (!isOpen) return;

    if (!menu.contains(event.target)) {
        closeMenu();
    }
});

document.addEventListener("keydown", event => {
    if (event.key === "Escape") {
        closeMenu();
    }
});

window.addEventListener("resize", closeMenu);
window.addEventListener("scroll", closeMenu, true);


/* =========================================================
   THEME
   ========================================================= */

function setTheme(theme) {
    activeTheme = theme;

    playground.dataset.theme = theme;

    const isDark = theme === "dark";

    themeSwitch.setAttribute("aria-checked", String(isDark));

    themeButton.querySelector("[data-icon]").dataset.icon =
        isDark ? "moon" : "sun";

    renderIcons();
}

function toggleTheme() {
    setTheme(activeTheme === "light" ? "dark" : "light");
}

themeSwitch.addEventListener("click", event => {
    event.stopPropagation();
    toggleTheme();
});

themeButton.addEventListener("click", toggleTheme);


/* =========================================================
   MENU ACTIONS
   ========================================================= */

menu.addEventListener("click", event => {
    const item = event.target.closest("[data-action]");

    if (!item) return;

    const action = item.dataset.action;

    if (action === "theme") {
        toggleTheme();
        return;
    }

    // Demonstration: active navigation item.
    const navigationItem = item.closest(".context-menu__group");

    if (navigationItem && item.classList.contains("context-menu__item")) {
        navigationItem.querySelectorAll(".context-menu__item")
            .forEach(row => row.classList.remove("is-active"));

        item.classList.add("is-active");
    }

    // Replace these with actual navigation or application actions.
    console.log("Context menu action:", action);

    closeMenu();
});


/* =========================================================
   INITIALIZATION
   ========================================================= */

renderIcons();
setTheme("light");
