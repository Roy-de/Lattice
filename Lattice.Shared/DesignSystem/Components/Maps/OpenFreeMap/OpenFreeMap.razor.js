const libraryUrl = "https://unpkg.com/maplibre-gl@5.6.2/dist/maplibre-gl.js";
const stylesheetUrl = "https://unpkg.com/maplibre-gl@5.6.2/dist/maplibre-gl.css";
const instances = new WeakMap();
let libraryPromise;
const debugPrefix = "[Lattice.OpenFreeMap]";

function debug(message, details) {
    if (details === undefined) console.info(`${debugPrefix} ${message}`);
    else console.info(`${debugPrefix} ${message}`, details);
}

function debugError(message, error, details) {
    console.error(`${debugPrefix} ${message}`, { details, error: error?.stack ?? error?.message ?? error });
}

function loadMapLibre() {
    if (window.maplibregl) {
        debug("MapLibre already exists on window.", { version: window.maplibregl.version });
        return Promise.resolve(window.maplibregl);
    }
    if (libraryPromise) {
        debug("Reusing the in-progress MapLibre load.");
        return libraryPromise;
    }

    libraryPromise = new Promise((resolve, reject) => {
        debug("Adding MapLibre stylesheet.", { url: stylesheetUrl });
        if (!document.querySelector("link[data-lattice-maplibre]")) {
            const link = document.createElement("link");
            link.rel = "stylesheet";
            link.href = stylesheetUrl;
            link.dataset.latticeMaplibre = "true";
            document.head.append(link);
        }

        const existing = document.querySelector("script[data-lattice-maplibre]");
        if (existing) {
            debug("Found an existing MapLibre script tag.", { url: existing.src, state: existing.dataset.latticeMaplibreState });
            if (window.maplibregl) return resolve(window.maplibregl);
            existing.addEventListener("load", () => {
                debug("Existing MapLibre script emitted load.", { hasGlobal: Boolean(window.maplibregl) });
                resolve(window.maplibregl);
            }, { once: true });
            existing.addEventListener("error", event => {
                debugError("Existing MapLibre script emitted error.", event, { url: existing.src });
                reject(new Error(`MapLibre script failed: ${existing.src}`));
            }, { once: true });
            return;
        }

        const script = document.createElement("script");
        script.src = libraryUrl;
        script.async = true;
        script.dataset.latticeMaplibre = "true";
        script.dataset.latticeMaplibreState = "loading";
        debug("Requesting MapLibre JavaScript.", { url: script.src, page: location.href });
        script.onload = () => {
            script.dataset.latticeMaplibreState = "loaded";
            debug("MapLibre JavaScript loaded.", { hasGlobal: Boolean(window.maplibregl), version: window.maplibregl?.version });
            resolve(window.maplibregl);
        };
        script.onerror = event => {
            script.dataset.latticeMaplibreState = "error";
            debugError("MapLibre JavaScript request failed.", event, { url: script.src });
            reject(new Error(`MapLibre script request failed: ${script.src}`));
        };
        document.head.append(script);
    }).then(library => {
        if (!library) throw new Error("MapLibre loaded without exposing its API.");
        return library;
    });
    libraryPromise = Promise.race([
        libraryPromise,
        new Promise((_, reject) => setTimeout(() => {
            const script = document.querySelector("script[data-lattice-maplibre]");
            debugError("MapLibre load timed out after 15 seconds.", null, {
                expectedUrl: libraryUrl,
                scriptUrl: script?.src,
                scriptState: script?.dataset.latticeMaplibreState,
                page: location.href
            });
            reject(new Error(`MapLibre load timed out (script state: ${script?.dataset.latticeMaplibreState ?? "missing"}).`));
        }, 15000))
    ]);
    return libraryPromise;
}

function styleUrl(name) {
    return `https://tiles.openfreemap.org/styles/${name}`;
}

function normalizeCoordinate(coordinate) {
    const longitude = Number(coordinate?.longitude ?? coordinate?.Longitude);
    const latitude = Number(coordinate?.latitude ?? coordinate?.Latitude);
    return Number.isFinite(longitude) && Number.isFinite(latitude) &&
        longitude >= -180 && longitude <= 180 && latitude >= -90 && latitude <= 90
        ? [longitude, latitude]
        : null;
}

function validColor(color, fallback) {
    return typeof color === "string" && CSS.supports("color", color) ? color : fallback;
}

function geoJsonFeatures(options) {
    const features = [];
    for (const path of options.paths ?? []) {
        const points = (path.points ?? path.Points ?? []).map(normalizeCoordinate).filter(Boolean);
        if (points.length < 2) continue;
        features.push({
            type: "Feature",
            properties: {
                id: path.id ?? path.Id ?? "",
                color: validColor(path.color ?? path.Color, "#075056"),
                width: Number(path.width ?? path.Width) || 4,
                opacity: Number(path.opacity ?? path.Opacity) || 0.9,
                dashed: Boolean(path.dashed ?? path.Dashed)
            },
            geometry: { type: "LineString", coordinates: points }
        });
    }

    for (const overlay of options.overlays ?? []) {
        const boundary = (overlay.boundary ?? overlay.Boundary ?? []).map(normalizeCoordinate).filter(Boolean);
        if (boundary.length < 3) continue;
        const first = boundary[0];
        const last = boundary[boundary.length - 1];
        if (first[0] !== last[0] || first[1] !== last[1]) boundary.push(first);
        features.push({
            type: "Feature",
            properties: {
                id: overlay.id ?? overlay.Id ?? "",
                label: overlay.label ?? overlay.Label ?? "",
                fillColor: validColor(overlay.fillColor ?? overlay.FillColor, "#0077FF"),
                lineColor: validColor(overlay.lineColor ?? overlay.LineColor, "#075056"),
                opacity: Math.max(0, Math.min(1, Number(overlay.opacity ?? overlay.Opacity) || 0.22))
            },
            geometry: { type: "Polygon", coordinates: [boundary] }
        });
    }
    return { type: "FeatureCollection", features };
}

function refreshLayers(map, options) {
    const sourceId = "lattice-map-overlays";
    const data = geoJsonFeatures(options);
    const source = map.getSource(sourceId);
    if (source) source.setData(data);
    else map.addSource(sourceId, { type: "geojson", data });

    if (!map.getLayer("lattice-map-area-fill")) {
        map.addLayer({
            id: "lattice-map-area-fill",
            type: "fill",
            source: sourceId,
            filter: ["==", ["geometry-type"], "Polygon"],
            paint: {
                "fill-color": ["get", "fillColor"],
                "fill-opacity": ["get", "opacity"]
            }
        });
        map.addLayer({
            id: "lattice-map-area-line",
            type: "line",
            source: sourceId,
            filter: ["==", ["geometry-type"], "Polygon"],
            paint: {
                "line-color": ["get", "lineColor"],
                "line-width": 2,
                "line-opacity": 0.95
            }
        });
        map.addLayer({
            id: "lattice-map-paths",
            type: "line",
            source: sourceId,
            filter: ["==", ["geometry-type"], "LineString"],
            paint: {
                "line-color": ["get", "color"],
                "line-width": ["get", "width"],
                "line-opacity": ["get", "opacity"],
                "line-dasharray": ["case", ["get", "dashed"], ["literal", [2, 2]], ["literal", [1, 0]]]
            }
        });
        map.addSource("lattice-map-route", {
            type: "geojson",
            lineMetrics: true,
            data: { type: "FeatureCollection", features: [] }
        });
        map.addLayer({
            id: "lattice-map-route-line",
            type: "line",
            source: "lattice-map-route",
            layout: { "line-cap": "round", "line-join": "round" },
            paint: {
                "line-width": 6,
                "line-opacity": 0.96,
                "line-gradient": ["interpolate", ["linear"], ["line-progress"], 0, "#111111", 1, validColor(options.routeAccentColor, "#FF5804")]
            }
        });
    }

    if (map.getLayer("lattice-map-route-line")) {
        map.setPaintProperty("lattice-map-route-line", "line-gradient", [
            "interpolate", ["linear"], ["line-progress"], 0, "#111111", 1,
            validColor(options.routeAccentColor, "#FF5804")
        ]);
    }

    applyTwoTone(map, options.twoTone);
}

function applyTwoTone(map, enabled) {
    for (const layer of map.getStyle()?.layers ?? []) {
        if (layer.type !== "line") continue;
        const id = layer.id.toLowerCase();
        const road = /road|street|motorway|highway|transportation/.test(id);
        if (!road) continue;
        const color = enabled ? "#A8B2B8" : null;
        if (color) {
            try { map.setPaintProperty(layer.id, "line-color", color); } catch { /* Ignore unsupported style layers. */ }
        }
        try { map.setPaintProperty(layer.id, "line-opacity", enabled ? 0.72 : 1); } catch { /* Layer may not expose line opacity. */ }
    }
}

function buildingLayers(map) {
    return (map.getStyle()?.layers ?? []).filter(layer => layer.type === "fill-extrusion").map(layer => layer.id);
}

function setBuildingHighlight(map, feature) {
    const sourceId = "lattice-map-selected-building";
    const source = map.getSource(sourceId);
    const data = feature
        ? {
            type: "FeatureCollection",
            features: [{
                type: "Feature",
                properties: {
                    height: Number(feature.properties?.render_height ?? feature.properties?.height) || 10,
                    base: Number(feature.properties?.render_min_height ?? feature.properties?.min_height) || 0,
                    fillColor: validColor(feature.destinationFillColor, "#FF5804")
                },
                geometry: feature.geometry
            }]
        }
        : { type: "FeatureCollection", features: [] };
    if (source) source.setData(data);
    else {
        map.addSource(sourceId, { type: "geojson", data });
        map.addLayer({
            id: "lattice-map-selected-building-fill",
            type: "fill-extrusion",
            source: sourceId,
            paint: {
                "fill-extrusion-color": ["get", "fillColor"],
                "fill-extrusion-height": ["get", "height"],
                "fill-extrusion-base": ["get", "base"],
                "fill-extrusion-opacity": 0.82
            }
        });
    }
}

function chooseBuildingFeature(map, event, layers) {
    const features = map.queryRenderedFeatures(event.point, { layers });
    const candidates = features.flatMap(feature => {
        const geometry = feature.geometry;
        const parts = geometry?.type === "Polygon"
            ? [geometry.coordinates]
            : geometry?.type === "MultiPolygon"
                ? geometry.coordinates ?? []
                : [];
        const projectedParts = parts.map(coordinates => ({ coordinates, ring: (coordinates?.[0] ?? []).map(point => map.project(point)) }));
        return projectedParts.map((part, partIndex) => {
            const { coordinates } = part;
            const pixels = part.ring;
            if (pixels.length < 4) return null;
            const inside = isPointInRing(event.point, pixels);
            const distance = inside ? 0 : distanceToRing(event.point, pixels);
            const singlePartFeature = {
                ...feature,
                geometry: { type: "Polygon", coordinates }
            };
            return { feature: singlePartFeature, center: buildingCenter(singlePartFeature), distance, partIndex, projectedParts };
        }).filter(Boolean);
    }).filter(Boolean);
    const nearest = candidates
        .filter(item => item.center && item.distance <= 80)
        .sort((left, right) => left.distance - right.distance)[0];
    if (!nearest) return null;
    const connectedIndexes = findConnectedParts(nearest.projectedParts, nearest.partIndex, 2.5);
    const coordinates = connectedIndexes.map(index => nearest.projectedParts[index].coordinates);
    nearest.feature.geometry = coordinates.length === 1
        ? { type: "Polygon", coordinates: coordinates[0] }
        : { type: "MultiPolygon", coordinates };
    nearest.center = buildingCenter(nearest.feature);
    nearest.selectedPartCount = connectedIndexes.length;
    return nearest;
}

function findConnectedParts(parts, selectedIndex, maxGapPixels) {
    const chosen = new Set([selectedIndex]);
    const queue = [selectedIndex];
    while (queue.length) {
        const current = queue.shift();
        for (let index = 0; index < parts.length; index++) {
            if (chosen.has(index) || !ringsWithinGap(parts[current].ring, parts[index].ring, maxGapPixels)) continue;
            chosen.add(index);
            queue.push(index);
        }
    }
    return [...chosen];
}

function ringsWithinGap(left, right, maxGap) {
    const leftBounds = ringBounds(left);
    const rightBounds = ringBounds(right);
    const dx = Math.max(0, leftBounds.minX - rightBounds.maxX, rightBounds.minX - leftBounds.maxX);
    const dy = Math.max(0, leftBounds.minY - rightBounds.maxY, rightBounds.minY - leftBounds.maxY);
    if (Math.hypot(dx, dy) > maxGap) return false;
    for (const point of left) if (distanceToRing(point, right) <= maxGap) return true;
    for (const point of right) if (distanceToRing(point, left) <= maxGap) return true;
    return false;
}

function ringBounds(ring) {
    return ring.reduce((bounds, point) => ({
        minX: Math.min(bounds.minX, point.x), maxX: Math.max(bounds.maxX, point.x),
        minY: Math.min(bounds.minY, point.y), maxY: Math.max(bounds.maxY, point.y)
    }), { minX: Infinity, maxX: -Infinity, minY: Infinity, maxY: -Infinity });
}

function isPointInRing(point, ring) {
    let inside = false;
    for (let i = 0, j = ring.length - 1; i < ring.length; j = i++) {
        const a = ring[i];
        const b = ring[j];
        const crosses = ((a.y > point.y) !== (b.y > point.y)) &&
            point.x < ((b.x - a.x) * (point.y - a.y)) / (b.y - a.y || Number.EPSILON) + a.x;
        if (crosses) inside = !inside;
    }
    return inside;
}

function distanceToRing(point, ring) {
    let nearest = Number.POSITIVE_INFINITY;
    for (let i = 0; i < ring.length - 1; i++) {
        const start = ring[i];
        const end = ring[i + 1];
        const dx = end.x - start.x;
        const dy = end.y - start.y;
        const lengthSquared = dx * dx + dy * dy;
        const t = lengthSquared === 0
            ? 0
            : Math.max(0, Math.min(1, ((point.x - start.x) * dx + (point.y - start.y) * dy) / lengthSquared));
        nearest = Math.min(nearest, Math.hypot(point.x - (start.x + t * dx), point.y - (start.y + t * dy)));
    }
    return nearest;
}

function buildingCenter(feature) {
    const polygons = feature.geometry?.type === "Polygon"
        ? [feature.geometry.coordinates]
        : feature.geometry?.type === "MultiPolygon"
            ? feature.geometry.coordinates
            : [];
    const points = polygons.flatMap(polygon => (polygon?.[0] ?? []).slice(0, -1));
    if (points.length === 0) return null;
    const sum = points.reduce((value, point) => [value[0] + point[0], value[1] + point[1]], [0, 0]);
    return [sum[0] / points.length, sum[1] / points.length];
}

function summarizeBuildingFeature(feature, index) {
    const geometry = feature.geometry;
    const polygonCount = geometry?.type === "Polygon"
        ? 1
        : geometry?.type === "MultiPolygon"
            ? geometry.coordinates?.length ?? 0
            : 0;
    const ringCounts = geometry?.type === "Polygon"
        ? [geometry.coordinates?.length ?? 0]
        : geometry?.type === "MultiPolygon"
            ? (geometry.coordinates ?? []).map(polygon => polygon.length)
            : [];
    return {
        index,
        layerId: feature.layer?.id,
        layerType: feature.layer?.type,
        source: feature.source ?? feature.layer?.source,
        sourceLayer: feature.sourceLayer ?? feature.layer?.["source-layer"],
        featureId: feature.id,
        geometryType: geometry?.type,
        polygonCount,
        ringCounts,
        properties: feature.properties,
        center: buildingCenter(feature)
    };
}

async function fetchRoute(state, routingUrl, accentColor) {
    if (!state.location || !state.destination) return;
    const [fromLng, fromLat] = state.location;
    const [toLng, toLat] = state.destination;
    const endpoint = `${routingUrl.replace(/\/$/, "")}/route/v1/driving/${fromLng},${fromLat};${toLng},${toLat}?overview=full&geometries=geojson&steps=false`;
    const response = await fetch(endpoint);
    if (!response.ok) throw new Error("Route service is unavailable.");
    const payload = await response.json();
    const route = payload.routes?.[0]?.geometry;
    if (!route?.coordinates?.length) throw new Error("No driving route was found.");
    const source = state.map.getSource("lattice-map-route");
    if (source) source.setData({ type: "Feature", properties: { accentColor }, geometry: route });
    const bounds = route.coordinates.reduce((result, point) => result.extend(point), new maplibregl.LngLatBounds(route.coordinates[0], route.coordinates[0]));
    state.map.fitBounds(bounds, { padding: 64, maxZoom: 15, duration: 500 });
}

function refreshPins(map, state, pins) {
    for (const marker of state.markers) marker.remove();
    state.markers = [];
    for (const pin of pins ?? []) {
        const position = normalizeCoordinate(pin.position ?? pin.Position);
        if (!position) continue;
        const element = document.createElement("button");
        element.type = "button";
        element.className = "lattice-map__pin";
        element.style.setProperty("--lattice-map-pin-color", validColor(pin.color ?? pin.Color, "#075056"));
        element.setAttribute("aria-label", pin.label ?? pin.Label ?? "Map marker");
        element.title = pin.label ?? pin.Label ?? "";
        element.addEventListener("click", () => {
            const description = pin.description ?? pin.Description;
            const label = pin.label ?? pin.Label ?? "";
            if (description || label) {
                state.popup?.remove();
                state.popup = new maplibregl.Popup({ offset: 18 })
                    .setLngLat(position)
                    .setText(description ? `${label}\n${description}` : label)
                    .addTo(map);
            }
        });
        state.markers.push(new maplibregl.Marker({ element, anchor: "bottom" }).setLngLat(position).addTo(map));
    }
}

export async function attach(element, options, dotNet) {
    debug("Starting map attach.", { options, elementConnected: element.isConnected, clientWidth: element.clientWidth, clientHeight: element.clientHeight });
    try {
        const maplibregl = await loadMapLibre();
        const center = normalizeCoordinate({ longitude: options.longitude, latitude: options.latitude }) ?? [0, 20];
        const basemapUrl = styleUrl(options.style);
        debug("Creating MapLibre map.", { basemapUrl, center, zoom: options.zoom });
        const map = new maplibregl.Map({
            container: element,
            style: basemapUrl,
            center,
            zoom: options.zoom,
            pitch: options.pitch,
            bearing: options.bearing,
            attributionControl: true,
            cooperativeGestures: true
        });
        const state = { map, markers: [], popup: null, options, dotNet, location: null, destination: null, locationMarker: null, selectedBuilding: null, buildingLayers: [] };
        instances.set(element, state);
        if (options.showNavigation) map.addControl(new maplibregl.NavigationControl(), "top-right");
        if (options.showScale) map.addControl(new maplibregl.ScaleControl({ maxWidth: 120, unit: "metric" }), "bottom-left");
        map.on("load", () => {
            debug("Map load event fired.", { styleLoaded: map.isStyleLoaded(), layers: map.getStyle()?.layers?.length });
            applyTwoTone(map, state.options.twoTone);
            state.buildingLayers = buildingLayers(map);
            debug("3D building layers detected.", { layers: state.buildingLayers });
            refreshLayers(map, state.options);
            refreshPins(map, state, state.options.pins);
        });
        map.on("style.load", () => debug("Basemap style loaded.", { url: basemapUrl, layers: map.getStyle()?.layers?.length }));
        map.on("sourcedata", event => {
            if (event.sourceId === "openmaptiles" || event.isSourceLoaded === false)
                debug("Basemap source data event.", { sourceId: event.sourceId, sourceDataType: event.sourceDataType, isSourceLoaded: event.isSourceLoaded });
        });
        map.on("error", event => {
            if (event?.error) debugError("MapLibre emitted an error.", event.error, {
                sourceId: event.sourceId,
                source: event.source,
                tile: event.tile,
                url: event.url,
                style: basemapUrl
            });
        });
        map.on("mousemove", event => {
            if (!state.options.enableBuildingSelection || state.buildingLayers.length === 0) return;
            map.getCanvas().style.cursor = chooseBuildingFeature(map, event, state.buildingLayers) ? "pointer" : "";
        });
        map.on("click", event => {
            if (!state.options.enableBuildingSelection || state.buildingLayers.length === 0) return;
            const hits = map.queryRenderedFeatures(event.point, { layers: state.buildingLayers });
            const selected = chooseBuildingFeature(map, event, state.buildingLayers);
            debug("Building pick diagnostic: rendered hits at click point.", {
                clickPoint: { x: event.point.x, y: event.point.y },
                queriedLayers: state.buildingLayers,
                hitCount: hits.length,
                hits: hits.map(summarizeBuildingFeature),
                selected: selected ? summarizeBuildingFeature(selected.feature, "chosen") : null
            });
            if (!selected) return;
            const { feature, center } = selected;
            state.selectedBuilding = feature;
            feature.destinationFillColor = state.options.routeAccentColor;
            setBuildingHighlight(map, feature);
            state.destination = center;
            state.destinationMarker?.remove();
            state.destinationMarker = new maplibregl.Marker({ color: validColor(state.options.routeAccentColor, "#FF5804") })
                .setLngLat(center).addTo(map);
            const label = feature.properties?.name ?? feature.properties?.name_en ?? "Selected building";
            state.dotNet?.invokeMethodAsync("NotifyBuildingDestination", center[0], center[1], String(label));
            if (state.options.routeFromCurrentLocation && state.location)
                fetchRoute(state, state.options.routingServiceUrl, state.options.routeAccentColor)
                    .catch(error => debugError("Building route request failed.", error));
            debug("3D building selected as destination; highlighting the clicked footprint and connected parts.", {
                label,
                center,
                selectedFeatureId: feature.id,
                selectedLayerId: feature.layer?.id,
                selectedSourceLayer: feature.sourceLayer ?? feature.layer?.["source-layer"],
                selectedGeometryType: feature.geometry?.type,
                selectedPolygonCount: feature.geometry?.type === "MultiPolygon" ? feature.geometry.coordinates?.length : 1,
                selectedConnectedPartCount: selected.selectedPartCount
            });
        });
        debug("Map instance created; waiting for style and tiles.");
        return null;
    } catch (error) {
        debugError("Map attach failed.", error, { style: styleUrl(options.style), page: location.href });
        return `Map attach failed: ${error?.message ?? error}`;
    }
}

export function update(element, options) {
    const state = instances.get(element);
    if (!state) return;
    const map = state.map;
    const styleChanged = state.options.style !== options.style;
    state.options = options;
    if (styleChanged) {
        map.setStyle(styleUrl(options.style));
        map.once("style.load", () => {
            applyTwoTone(map, options.twoTone);
            state.buildingLayers = buildingLayers(map);
            refreshLayers(map, options);
            refreshPins(map, state, options.pins);
        });
    } else if (map.isStyleLoaded()) {
        state.buildingLayers = buildingLayers(map);
        refreshLayers(map, options);
        refreshPins(map, state, options.pins);
    }
    map.easeTo({
        center: [options.longitude, options.latitude],
        zoom: options.zoom,
        pitch: options.pitch,
        bearing: options.bearing,
        duration: 350
    });
}

export async function search(element, query, serviceUrl) {
    const url = `${serviceUrl.replace(/\/$/, "")}/search?format=jsonv2&limit=5&q=${encodeURIComponent(query)}`;
    const response = await fetch(url, { headers: { Accept: "application/json" } });
    if (!response.ok) throw new Error("Geocoding service is unavailable.");
    const results = await response.json();
    return results.map(item => ({
        label: item.display_name,
        longitude: Number(item.lon),
        latitude: Number(item.lat)
    })).filter(item => Number.isFinite(item.longitude) && Number.isFinite(item.latitude));
}

export function setDestination(element, destination, routingUrl, accentColor, routeEnabled) {
    const state = instances.get(element);
    if (!state) return;
    state.destination = normalizeCoordinate(destination);
    if (state.destination) state.map.flyTo({ center: state.destination, zoom: Math.max(state.map.getZoom(), 13) });
    if (routeEnabled) fetchRoute(state, routingUrl, accentColor).catch(error => console.warn("Route request failed", error));
}

export async function locate(element, routingUrl, accentColor, routeEnabled) {
    const state = instances.get(element);
    if (!state) throw new Error("The map is not ready.");
    if (!navigator.geolocation) throw new Error("Location is not supported by this browser.");
    const position = await new Promise((resolve, reject) => navigator.geolocation.getCurrentPosition(resolve, reject, {
        enableHighAccuracy: true,
        timeout: 12000,
        maximumAge: 30000
    }));
    state.location = [position.coords.longitude, position.coords.latitude];
    state.locationMarker?.remove();
    const markerElement = document.createElement("div");
    markerElement.className = "lattice-map__my-location";
    markerElement.setAttribute("aria-hidden", "true");
    state.locationMarker = new maplibregl.Marker({ element: markerElement }).setLngLat(state.location).addTo(state.map);
    state.map.flyTo({ center: state.location, zoom: Math.max(state.map.getZoom(), 14) });
    if (routeEnabled && state.destination) await fetchRoute(state, routingUrl, accentColor);
    return { longitude: state.location[0], latitude: state.location[1] };
}

export function detach(element) {
    const state = instances.get(element);
    if (!state) return;
    state.popup?.remove();
    state.destinationMarker?.remove();
    state.markers.forEach(marker => marker.remove());
    state.locationMarker?.remove();
    state.map.remove();
    instances.delete(element);
}
