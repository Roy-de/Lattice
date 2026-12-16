const componentType = "application/x-lattice-designer-component";
const nodeType = "application/x-lattice-designer-node";
const attachedCanvases = new WeakMap();
const attachedHierarchies = new WeakMap();
let paletteClickSuppressionUntil = 0;
let activeDesignerDrag = { componentName: "", componentId: "" };

const closestElement = (target, selector) =>
    target instanceof Element ? target.closest(selector) : null;

function dragPayload(dataTransfer) {
    return {
        componentName: dataTransfer.getData(componentType) || activeDesignerDrag.componentName,
        componentId: dataTransfer.getData(nodeType) || activeDesignerDrag.componentId
    };
}

function isDesignerDrag(dataTransfer) {
    return dataTransfer.types.includes(componentType) || dataTransfer.types.includes(nodeType);
}

function createSvgElement(name, attributes = {}) {
    const element = document.createElementNS("http://www.w3.org/2000/svg", name);
    for (const [key, value] of Object.entries(attributes)) element.setAttribute(key, value);
    return element;
}

export function attach(root, dotNet) {
    if (attachedCanvases.has(root)) return;

    const svg = root.querySelector(".designer-canvas__interaction-overlay");
    let layoutData = [];
    let contentTargetIds = new Set();
    let highlightMode = "automatic";
    let selectedId = "";
    let selectedAncestors = [];
    let rootComponentId = "";
    let hoveredLayoutId = "";
    let currentDrop = null;
    let lastValidationKey = "";
    let validationRevision = 0;
    let canvasClickSuppressionUntil = 0;
    let resizeObserver = null;
    let renderScheduled = false;
    let viewport = null;
    const observedGeometry = new Set();

    const nodeBounds = node => {
        if (!node) return null;
        const bounds = node.getBoundingClientRect();
        if (bounds.width > 0 && bounds.height > 0) return bounds;
        const children = Array.from(node.children).map(child => child.getBoundingClientRect())
            .filter(rect => rect.width > 0 && rect.height > 0);
        if (!children.length) return bounds;
        const left = Math.min(...children.map(rect => rect.left));
        const top = Math.min(...children.map(rect => rect.top));
        const right = Math.max(...children.map(rect => rect.right));
        const bottom = Math.max(...children.map(rect => rect.bottom));
        return { left, top, right, bottom, width: right - left, height: bottom - top };
    };

    const markNodes = () => {
        syncViewport();
        const currentGeometry = new Set();
        root.querySelectorAll(".sdui-designer-node[data-component-id]").forEach(node => {
            Array.from(node.children).forEach(child => {
                child.setAttribute("draggable", "true");
                currentGeometry.add(child);
                if (!observedGeometry.has(child)) resizeObserver?.observe(child);
            });
        });
        for (const previous of observedGeometry) {
            if (currentGeometry.has(previous)) continue;
            resizeObserver?.unobserve(previous);
            observedGeometry.delete(previous);
        }
        currentGeometry.forEach(element => observedGeometry.add(element));
    };

    const syncViewport = () => {
        const nextViewport = root.querySelector(".designer-canvas__viewport");
        if (nextViewport === viewport) return;
        if (viewport) {
            viewport.removeEventListener("scroll", scheduleRender);
            resizeObserver?.unobserve(viewport);
        }
        viewport = nextViewport;
        if (viewport) {
            resizeObserver?.observe(viewport);
            viewport.addEventListener("scroll", scheduleRender, { passive: true });
        }
    };

    const scheduleRender = () => {
        if (renderScheduled) return;
        renderScheduled = true;
        requestAnimationFrame(() => {
            renderScheduled = false;
            renderOverlay();
        });
    };

    const clearDropVisual = () => {
        currentDrop = null;
        lastValidationKey = "";
        validationRevision++;
        root.querySelectorAll(".sdui-designer-node--drop-inside, .sdui-designer-node--drop-before, .sdui-designer-node--drop-after, .sdui-designer-node--drop-invalid")
            .forEach(node => node.classList.remove(
                "sdui-designer-node--drop-inside", "sdui-designer-node--drop-before",
                "sdui-designer-node--drop-after", "sdui-designer-node--drop-invalid"));
        renderOverlay();
    };

    const onPaletteDragStart = event => {
        const item = closestElement(event.target, "[data-designer-component]");
        if (!item) return;
        event.dataTransfer.setData(componentType, item.dataset.designerComponent);
        activeDesignerDrag = { componentName: item.dataset.designerComponent, componentId: "" };
        event.dataTransfer.effectAllowed = "copy";
        event.dataTransfer.setDragImage(item, Math.min(40, item.offsetWidth / 2), Math.min(20, item.offsetHeight / 2));
        item.classList.add("component-palette__item--dragging");
    };

    const onPaletteDragEnd = event => {
        const item = closestElement(event.target, "[data-designer-component]");
        if (!item) return;
        item?.classList.remove("component-palette__item--dragging");
        paletteClickSuppressionUntil = performance.now() + 450;
        activeDesignerDrag = { componentName: "", componentId: "" };
    };

    const onPaletteClick = event => {
        if (performance.now() > paletteClickSuppressionUntil) return;
        if (!closestElement(event.target, "[data-designer-component]")) return;
        event.preventDefault();
        event.stopImmediatePropagation();
    };

    const onCanvasDragEnd = () => {
        root.querySelectorAll(".sdui-designer-node--drag-source").forEach(node =>
            node.classList.remove("sdui-designer-node--drag-source"));
        clearDropVisual();
        canvasClickSuppressionUntil = performance.now() + 450;
        activeDesignerDrag = { componentName: "", componentId: "" };
    };

    const onCanvasClickAfterDrag = event => {
        if (performance.now() > canvasClickSuppressionUntil ||
            !closestElement(event.target, ".sdui-designer-node[data-component-id]")) return;
        event.preventDefault();
        event.stopImmediatePropagation();
    };

    const onDragStart = event => {
        const node = closestElement(event.target, ".sdui-designer-node[data-component-id]");
        if (!node || !root.contains(node)) return;
        node.classList.add("sdui-designer-node--drag-source");
        event.dataTransfer.setData(nodeType, node.dataset.componentId);
        activeDesignerDrag = { componentName: "", componentId: node.dataset.componentId };
        event.dataTransfer.effectAllowed = "move";
    };

    const resolveZone = (event, target, insideAllowed) => {
        if (!target) return { inside: true, after: false };
        const bounds = nodeBounds(target);
        const xRatio = bounds.width > 0
            ? Math.max(0, Math.min(1, (event.clientX - bounds.left) / bounds.width))
            : 0.5;
        const yRatio = bounds.height > 0
            ? Math.max(0, Math.min(1, (event.clientY - bounds.top) / bounds.height))
            : 0.5;
        const inside = insideAllowed && xRatio > 0.2 && xRatio < 0.8 && yRatio > 0.2 && yRatio < 0.8;
        const xEdgeDistance = Math.min(xRatio, 1 - xRatio);
        const yEdgeDistance = Math.min(yRatio, 1 - yRatio);
        const axis = xEdgeDistance < yEdgeDistance ? "horizontal" : "vertical";
        const ratio = axis === "horizontal" ? xRatio : yRatio;
        return { inside, after: ratio >= 0.5, axis };
    };

    const onDragOver = async event => {
        if (!isDesignerDrag(event.dataTransfer)) return;
        event.preventDefault();
        const payload = dragPayload(event.dataTransfer);
        const target = closestElement(event.target, ".sdui-designer-node[data-component-id]");
        const zone = resolveZone(event, target, target?.dataset.canAcceptChildren === "true");
        const targetId = target?.dataset.componentId ?? "";
        const key = `${payload.componentName}|${payload.componentId}|${targetId}|${zone.inside}|${zone.after}|${zone.axis}`;
        if (key === lastValidationKey) return;
        lastValidationKey = key;
        currentDrop = {
            target: target ?? root.querySelector(`.sdui-designer-node[data-component-id="${CSS.escape(rootComponentId)}"]`),
            targetId, ...zone, valid: null
        };
        root.querySelectorAll(".sdui-designer-node--drop-inside, .sdui-designer-node--drop-before, .sdui-designer-node--drop-after, .sdui-designer-node--drop-invalid")
            .forEach(node => node.classList.remove(
                "sdui-designer-node--drop-inside", "sdui-designer-node--drop-before",
                "sdui-designer-node--drop-after", "sdui-designer-node--drop-invalid"));
        renderOverlay();
        const revision = ++validationRevision;
        try {
            const valid = await dotNet.invokeMethodAsync(
                "ValidateCanvasDrop", payload.componentName, payload.componentId,
                targetId, zone.after, zone.inside);
            if (revision !== validationRevision || !currentDrop || key !== lastValidationKey) return;
            currentDrop.valid = valid;
            if (target) {
                target.classList.toggle("sdui-designer-node--drop-invalid", !valid);
                target.classList.toggle("sdui-designer-node--drop-inside", valid && zone.inside);
                target.classList.toggle("sdui-designer-node--drop-before", valid && !zone.inside && !zone.after);
                target.classList.toggle("sdui-designer-node--drop-after", valid && !zone.inside && zone.after);
            }
            renderOverlay();
        } catch { /* A detached component can no longer validate the transient target. */ }
    };

    const onDrop = async event => {
        if (!isDesignerDrag(event.dataTransfer)) return;
        event.preventDefault();
        canvasClickSuppressionUntil = performance.now() + 450;
        const payload = dragPayload(event.dataTransfer);
        const target = closestElement(event.target, ".sdui-designer-node[data-component-id]");
        const zone = resolveZone(event, target, target?.dataset.canAcceptChildren === "true");
        try {
            await dotNet.invokeMethodAsync(
                "HandleCanvasDrop", payload.componentName, payload.componentId,
                target?.dataset.componentId ?? "", zone.after, zone.inside);
        } finally {
            clearDropVisual();
        }
    };

    const onPointerMove = event => {
        const component = closestElement(event.target, ".sdui-designer-node[data-component-id]");
        const layout = component?.dataset.isLayout === "true" ? component :
            component?.parentElement?.closest(".sdui-designer-node[data-is-layout='true']");
        const nextId = layout?.dataset.componentId ?? "";
        if (nextId === hoveredLayoutId) return;
        hoveredLayoutId = nextId;
        renderOverlay();
    };

    const onPointerLeave = () => {
        if (!hoveredLayoutId) return;
        hoveredLayoutId = "";
        renderOverlay();
    };

    function renderOverlay() {
        if (!svg) return;
        svg.replaceChildren();
        const bounds = root.getBoundingClientRect();
        svg.setAttribute("viewBox", `0 0 ${Math.max(1, root.clientWidth)} ${Math.max(1, root.clientHeight)}`);
        svg.setAttribute("width", `${root.clientWidth}`);
        svg.setAttribute("height", `${root.clientHeight}`);
        const layoutById = new Map(layoutData.map(item => [item.id, item]));
        const layoutDepth = layout => {
            let depth = 0;
            let parentId = layout.parentId;
            const visited = new Set([layout.id]);
            while (parentId && layoutById.has(parentId) && !visited.has(parentId)) {
                visited.add(parentId);
                depth++;
                parentId = layoutById.get(parentId).parentId;
            }
            return depth;
        };
        const drawIds = new Set();
        const hoveredAncestors = new Set();
        let hoveredParentId = layoutById.get(hoveredLayoutId)?.parentId;
        while (hoveredParentId && !hoveredAncestors.has(hoveredParentId)) {
            hoveredAncestors.add(hoveredParentId);
            hoveredParentId = layoutById.get(hoveredParentId)?.parentId;
        }
        if (highlightMode === "always") {
            layoutData.forEach(item => drawIds.add(item.id));
        } else if (highlightMode === "automatic") {
            if (layoutById.has(hoveredLayoutId)) drawIds.add(hoveredLayoutId);
            hoveredAncestors.forEach(id => drawIds.add(id));
            if (layoutById.has(selectedId)) drawIds.add(selectedId);
            selectedAncestors.forEach(id => drawIds.add(id));
        } else if (highlightMode === "selected") {
            if (layoutById.has(selectedId)) drawIds.add(selectedId);
            selectedAncestors.forEach(id => drawIds.add(id));
        } else if (layoutById.has(selectedId)) {
            drawIds.add(selectedId);
        }

        for (const layout of layoutData) {
            if (!drawIds.has(layout.id)) continue;
            const node = root.querySelector(`.sdui-designer-node[data-component-id="${CSS.escape(layout.id)}"]`);
            if (!node) continue;
            const rect = nodeBounds(node);
            const x = rect.left - bounds.left;
            const y = rect.top - bounds.top;
            const width = rect.width;
            const height = rect.height;
            if (width <= 0 || height <= 0) continue;
            const kind = layout.id === selectedId ? "selected" :
                selectedAncestors.includes(layout.id) ? "parent" :
                    layout.id === hoveredLayoutId ? "hover" :
                        hoveredAncestors.has(layout.id) ? "parent" :
                            layout.parentId && drawIds.has(layout.parentId) ? "nested" : "layout";
            const depth = layoutDepth(layout);
            const fillStrength = Math.min(5 + depth * 2, 29);
            svg.append(createSvgElement("rect", {
                x, y, width, height, rx: 2,
                class: `designer-layout-outline designer-layout-outline--${kind}`,
                style: `--designer-layout-fill-strength: ${fillStrength}%`
            }));
            if (width > 44 && height > 24) {
                const labelWidth = Math.min(Math.max(layout.name.length * 6.5 + 14, 48), width - 8);
                svg.append(createSvgElement("rect", {
                    x: x + 4, y: Math.max(2, y - 18), width: labelWidth, height: 16, rx: 3,
                    class: `designer-layout-label designer-layout-label--${kind}`
                }));
                const label = createSvgElement("text", {
                    x: x + 10, y: Math.max(13, y - 7),
                    class: `designer-layout-label-text designer-layout-label-text--${kind}`
                });
                label.textContent = layout.name;
                svg.append(label);
            }
        }

        if (currentDrop) {
            const target = currentDrop.target;
            const rect = nodeBounds(target);
            if (rect) {
                const x = rect.left - bounds.left;
                const y = rect.top - bounds.top;
                const width = rect.width;
                const height = rect.height;
                if (currentDrop.inside) {
                    svg.append(createSvgElement("rect", {
                        x, y, width, height, rx: 2,
                        class: `designer-drop-outline ${currentDrop.valid === null ? "designer-drop-outline--pending" : currentDrop.valid ? "designer-drop-outline--valid" : "designer-drop-outline--invalid"}`
                    }));
                } else {
                    const after = currentDrop.after;
                    const line = currentDrop.axis === "horizontal"
                        ? { x1: after ? x + width : x, x2: after ? x + width : x, y1: y, y2: y + height }
                        : { x1: x, x2: x + width, y1: after ? y + height : y, y2: after ? y + height : y };
                    svg.append(createSvgElement("line", {
                        ...line,
                        class: `designer-drop-indicator ${currentDrop.valid === null ? "designer-drop-indicator--pending" : currentDrop.valid ? "designer-drop-indicator--valid" : "designer-drop-indicator--invalid"}`
                    }));
                }
            }
        }
    }

    const clearOnLeave = event => {
        if (!root.contains(event.relatedTarget)) clearDropVisual();
    };
    const observer = new MutationObserver(records => {
        if (records.some(record => !svg || (record.target !== svg && !svg.contains(record.target)))) {
            markNodes();
        }
    });
    observer.observe(root, { childList: true, subtree: true });
    resizeObserver = new ResizeObserver(scheduleRender);
    resizeObserver.observe(root);
    markNodes();
    document.addEventListener("dragstart", onPaletteDragStart);
    document.addEventListener("dragend", onPaletteDragEnd);
    document.addEventListener("click", onPaletteClick, true);
    root.addEventListener("dragstart", onDragStart);
    root.addEventListener("dragover", onDragOver);
    root.addEventListener("drop", onDrop);
    root.addEventListener("dragleave", clearOnLeave);
    root.addEventListener("dragend", onCanvasDragEnd);
    root.addEventListener("click", onCanvasClickAfterDrag, true);
    root.addEventListener("pointermove", onPointerMove, { passive: true });
    root.addEventListener("pointerleave", onPointerLeave);
    attachedCanvases.set(root, {
        observer, onPaletteDragStart, onPaletteDragEnd, onPaletteClick,
        onDragStart, onDragOver, onDrop, clearOnLeave, clearDropVisual, onCanvasDragEnd, onCanvasClickAfterDrag, onPointerMove, onPointerLeave,
        observer, resizeObserver, getViewport: () => viewport, scheduleRender,
        sync(layouts, contentTargets, mode, selected, ancestors, rootId) {
            layoutData = (layouts ?? []).map(item => ({
                id: item.id ?? item.Id,
                name: item.name ?? item.Name,
                parentId: item.parentId ?? item.ParentId
            }));
            contentTargetIds = new Set(contentTargets ?? []);
            highlightMode = mode;
            selectedId = selected ?? "";
            selectedAncestors = ancestors ?? [];
            rootComponentId = rootId ?? "";
            for (const node of root.querySelectorAll(".sdui-designer-node[data-component-id]")) {
                node.dataset.isLayout = String(layoutData.some(item => item.id === node.dataset.componentId));
                node.dataset.canAcceptChildren = String(contentTargetIds.has(node.dataset.componentId));
            }
            renderOverlay();
        }
    });
}

export function syncLayoutHighlights(root, layouts, contentTargets, mode, selectedId, ancestors, rootId) {
    attachedCanvases.get(root)?.sync(layouts, contentTargets, mode, selectedId, ancestors, rootId);
}

export function attachHierarchy(root, dotNet) {
    if (attachedHierarchies.has(root)) return;
    const markRows = () => root.querySelectorAll(".component-hierarchy-item__row[data-component-id]")
        .forEach(row => {
            const button = row.querySelector(".component-hierarchy-item__select");
            if (button && row.dataset.isRoot !== "true") button.setAttribute("draggable", "true");
        });

    let activeSourceId = "";
    let lastKey = "";
    let validationRevision = 0;
    let clickSuppressionUntil = 0;

    const onDragStart = event => {
        const row = closestElement(event.target, ".component-hierarchy-item__row[data-component-id]");
        if (!row || row.dataset.isRoot === "true") return;
        activeSourceId = row.dataset.componentId;
        activeDesignerDrag = { componentName: "", componentId: activeSourceId };
        event.dataTransfer.setData(nodeType, activeSourceId);
        event.dataTransfer.effectAllowed = "move";
        row.classList.add("component-hierarchy-item__row--dragging");
    };
    const onDragEnd = () => {
        root.querySelectorAll(".component-hierarchy-item__row").forEach(row =>
            row.classList.remove("component-hierarchy-item__row--dragging"));
        clearDropTargets();
        activeSourceId = "";
        lastKey = "";
        validationRevision++;
        clickSuppressionUntil = performance.now() + 450;
        activeDesignerDrag = { componentName: "", componentId: "" };
    };
    const onClickAfterDrag = event => {
        if (performance.now() > clickSuppressionUntil ||
            !closestElement(event.target, ".component-hierarchy-item__select")) return;
        event.preventDefault();
        event.stopImmediatePropagation();
    };
    const clearDropTargets = () => root.querySelectorAll(".component-hierarchy-item__row")
        .forEach(row => row.classList.remove(
            "component-hierarchy-item__row--drop-inside",
            "component-hierarchy-item__row--drop-before",
            "component-hierarchy-item__row--drop-after",
            "component-hierarchy-item__row--drop-invalid"));

    const onDragOver = async event => {
        if (!event.dataTransfer.types.includes(nodeType)) return;
        const target = closestElement(event.target, ".component-hierarchy-item__row[data-component-id]");
        if (!target) return;
        event.preventDefault();
        const rect = target.getBoundingClientRect();
        const ratio = rect.height ? (event.clientY - rect.top) / rect.height : 0.5;
        const inside = target.dataset.canAcceptChildren === "true" && ratio > 0.25 && ratio < 0.75;
        const after = ratio >= 0.5;
        const sourceId = dragPayload(event.dataTransfer).componentId || activeSourceId;
        const key = `${sourceId}|${target.dataset.componentId}|${inside}|${after}`;
        if (key === lastKey) return;
        lastKey = key;
        clearDropTargets();
        target.classList.add(inside ? "component-hierarchy-item__row--drop-inside" :
            after ? "component-hierarchy-item__row--drop-after" : "component-hierarchy-item__row--drop-before");
        const revision = ++validationRevision;
        try {
            const valid = await dotNet.invokeMethodAsync(
                "ValidateHierarchyDrop", sourceId, target.dataset.componentId, inside, after);
            if (revision !== validationRevision) return;
            target.classList.toggle("component-hierarchy-item__row--drop-invalid", !valid);
        } catch { /* A removed hierarchy row cannot be a drop target. */ }
    };
    const onDrop = async event => {
        if (!event.dataTransfer.types.includes(nodeType)) return;
        const target = closestElement(event.target, ".component-hierarchy-item__row[data-component-id]");
        if (!target) return;
        event.preventDefault();
        const rect = target.getBoundingClientRect();
        const ratio = rect.height ? (event.clientY - rect.top) / rect.height : 0.5;
        const inside = target.dataset.canAcceptChildren === "true" && ratio > 0.25 && ratio < 0.75;
        const after = ratio >= 0.5;
        const sourceId = dragPayload(event.dataTransfer).componentId || activeSourceId;
        try {
            await dotNet.invokeMethodAsync(
                "HandleHierarchyDrop", sourceId, target.dataset.componentId, inside, after);
        } finally {
            onDragEnd();
        }
    };
    const clearOnLeave = event => {
        if (!root.contains(event.relatedTarget)) {
            clearDropTargets();
            lastKey = "";
            validationRevision++;
        }
    };
    const observer = new MutationObserver(markRows);
    observer.observe(root, { childList: true, subtree: true });
    markRows();
    root.addEventListener("dragstart", onDragStart);
    root.addEventListener("dragend", onDragEnd);
    root.addEventListener("dragover", onDragOver);
    root.addEventListener("drop", onDrop);
    root.addEventListener("dragleave", clearOnLeave);
    root.addEventListener("click", onClickAfterDrag, true);
    attachedHierarchies.set(root, { observer, onDragStart, onDragEnd, onDragOver, onDrop, clearOnLeave, onClickAfterDrag });
}

export function calculateFitZoom(root, width, height) {
    const viewport = root.querySelector(".designer-canvas__viewport");
    if (!viewport || width <= 0 || height <= 0) return 100;
    const style = getComputedStyle(viewport);
    const availableWidth = viewport.clientWidth - parseFloat(style.paddingLeft) - parseFloat(style.paddingRight);
    const availableHeight = viewport.clientHeight - parseFloat(style.paddingTop) - parseFloat(style.paddingBottom);
    const scale = Math.min(availableWidth / width, availableHeight / height, 1);
    return Math.max(25, Math.floor(scale * 20) * 5);
}

export function detach(root) {
    const handlers = attachedCanvases.get(root);
    if (!handlers) return;
    handlers.onCanvasDragEnd();
    handlers.observer.disconnect();
    document.removeEventListener("dragstart", handlers.onPaletteDragStart);
    document.removeEventListener("dragend", handlers.onPaletteDragEnd);
    document.removeEventListener("click", handlers.onPaletteClick, true);
    root.removeEventListener("dragstart", handlers.onDragStart);
    root.removeEventListener("dragover", handlers.onDragOver);
    root.removeEventListener("drop", handlers.onDrop);
    root.removeEventListener("dragleave", handlers.clearOnLeave);
    root.removeEventListener("click", handlers.onClickAfterDrag, true);
    root.removeEventListener("dragend", handlers.onCanvasDragEnd);
    root.removeEventListener("click", handlers.onCanvasClickAfterDrag, true);
    root.removeEventListener("pointermove", handlers.onPointerMove);
    root.removeEventListener("pointerleave", handlers.onPointerLeave);
    handlers.resizeObserver.disconnect();
    handlers.getViewport()?.removeEventListener("scroll", handlers.scheduleRender);
    attachedCanvases.delete(root);
}

export function detachHierarchy(root) {
    const handlers = attachedHierarchies.get(root);
    if (!handlers) return;
    handlers.onDragEnd();
    handlers.observer.disconnect();
    root.removeEventListener("dragstart", handlers.onDragStart);
    root.removeEventListener("dragend", handlers.onDragEnd);
    root.removeEventListener("dragover", handlers.onDragOver);
    root.removeEventListener("drop", handlers.onDrop);
    root.removeEventListener("dragleave", handlers.clearOnLeave);
    attachedHierarchies.delete(root);
}
