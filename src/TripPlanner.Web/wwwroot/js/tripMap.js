// Built-in trip map interop. Renders trip item locations with Leaflet + OpenStreetMap tiles,
// fits all markers on first launch, then leaves native pan/zoom enabled. Leaflet is loaded on
// demand from the bundled assets under wwwroot/lib/leaflet so no map key reaches the browser.

// Single, swappable tile source (OpenStreetMap requires visible attribution).
const TILE_URL = 'https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png';
const TILE_ATTRIBUTION = '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors';

const maps = new Map();
let nextId = 1;
let leafletPromise = null;

function ensureLeaflet() {
    if (leafletPromise) {
        return leafletPromise;
    }
    const styles = new Promise((resolve, reject) => {
        let link = document.querySelector('link[data-leaflet]');
        if (link?.sheet) {
            resolve();
            return;
        }
        if (!link) {
            link = document.createElement('link');
            link.rel = 'stylesheet';
            link.href = 'lib/leaflet/leaflet.css';
            link.setAttribute('data-leaflet', '');
        }
        link.addEventListener('load', resolve, { once: true });
        link.addEventListener('error', () => {
            link.remove();
            reject(new Error('Failed to load Leaflet styles.'));
        }, { once: true });
        if (!link.isConnected) document.head.appendChild(link);
    });
    const script = new Promise((resolve, reject) => {
        if (window.L) {
            resolve();
            return;
        }
        const script = document.createElement('script');
        script.src = 'lib/leaflet/leaflet.js';
        script.async = true;
        script.onload = () => resolve();
        script.onerror = () => {
            script.remove();
            reject(new Error('Failed to load Leaflet.'));
        };
        document.head.appendChild(script);
    });
    leafletPromise = Promise.all([styles, script]).catch(error => {
        leafletPromise = null;
        throw error;
    });
    return leafletPromise;
}

function createMarkerIcon(L) {
    // The pin is drawn in CSS from design tokens; the html is a constant string and no data reaches it.
    return L.divIcon({
        className: 'tp-map-marker',
        html: '<span class="tp-map-pin"></span>',
        iconSize: [44, 44],
        iconAnchor: [22, 44],
        popupAnchor: [0, -40]
    });
}

function buildPopup(point, dotNetRef) {
    const container = document.createElement('div');
    container.className = 'tp-map-popup';

    const heading = document.createElement('div');
    heading.className = 'fw-semibold';
    heading.textContent = point.title;
    container.appendChild(heading);

    if (point.location) {
        const sub = document.createElement('div');
        sub.className = 'small text-secondary';
        sub.textContent = point.location;
        container.appendChild(sub);
    }

    if (point.editUrl) {
        const link = document.createElement('a');
        link.className = 'btn btn-sm btn-link p-0 mt-1';
        link.href = point.editUrl;
        link.textContent = 'Open item';
        container.appendChild(link);
    }

    return container;
}

export async function init(element, points, dotNetRef, options) {
    await ensureLeaflet();
    const L = window.L;
    const icon = createMarkerIcon(L);

    const map = L.map(element, { scrollWheelZoom: true });
    L.tileLayer(TILE_URL, { maxZoom: 19, attribution: TILE_ATTRIBUTION }).addTo(map);

    const markers = [];
    for (const point of points ?? []) {
        const marker = L.marker([point.latitude, point.longitude], { icon }).addTo(map);
        // A div icon has no alt text, so give it the same accessible name the image marker had. The element only exists once the map has a view.
        marker.on('add', () => marker.getElement()?.setAttribute('aria-label', 'Marker'));
        marker.bindPopup(buildPopup(point, dotNetRef));
        markers.push(marker);
    }

    if (markers.length === 1) {
        // A single point can't form a bounds; center on it at a reasonable zoom.
        map.setView(markers[0].getLatLng(), options?.singlePointZoom ?? 13);
    } else if (markers.length > 1) {
        map.fitBounds(L.featureGroup(markers).getBounds(), { padding: [40, 40] });
    } else {
        // No markers: show a wide default view (the modal normally shows an empty state instead).
        map.setView([20, 0], 2);
    }

    // Hidden tabs have no layout size. Update only after the canvas becomes visible.
    const observer = new ResizeObserver(entries => {
        if (entries.some(entry => entry.contentRect.width > 0 && entry.contentRect.height > 0)) {
            map.invalidateSize({ pan: false });
        }
    });
    observer.observe(element);

    const id = 'tripmap-' + nextId++;
    maps.set(id, { map, observer });
    return id;
}

export function dispose(id) {
    const state = maps.get(id);
    if (state) {
        state.observer.disconnect();
        state.map.remove();
        maps.delete(id);
    }
}
