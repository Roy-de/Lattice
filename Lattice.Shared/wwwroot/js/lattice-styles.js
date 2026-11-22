
window.lattice = window.lattice || {};

window.lattice.styles = window.lattice.styles || {};

window.lattice.styles.set = function (id, css) {
    let style = document.getElementById(id);

    if (!style) {
        style = document.createElement("style");
        style.id = id;
        document.head.appendChild(style);
    }

    style.textContent = css;
};

console.log("[Lattice] Styles module loaded");
