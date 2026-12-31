// The default import is the real Leaflet object. `import * as L` is a copy, so plugins such as markercluster are missing from it.
import L from 'leaflet';

/** Amman, where the city's districts are. */
export const CITY_CENTRE: L.LatLngTuple = [31.957, 35.905];

export function createMap(element: HTMLElement, centre: L.LatLngExpression = CITY_CENTRE, zoom = 13): L.Map {
  const map = L.map(element).setView(centre, zoom);
  L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', { maxZoom: 19, attribution: '&copy; OpenStreetMap contributors' }).addTo(map);
  // Leaflet measures its box once. Follow later size changes (page layout, dialogs, rotation) so no part stays grey.
  const resize = new ResizeObserver(() => map.invalidateSize({ animate: false }));
  resize.observe(element);
  map.on('unload', () => resize.disconnect());
  return map;
}

/** A design-system pin. `text` must be our own short value (a number), never user input. */
export function pinIcon(attribute: 'priority' | 'condition', value: string, text: string | number): L.DivIcon {
  return L.divIcon({ className: '', html: `<span class="pin" data-${attribute}="${value}"><span>${text}</span></span>`, iconSize: [30, 30], iconAnchor: [15, 36], popupAnchor: [0, -34] });
}

/** Popup content built with textContent, so names from the database are never read as HTML. */
export function popup(title: string, text: string, action: string, open: () => void,
  additional?: { label: string; run: () => void }): HTMLElement {
  const root = document.createElement('div');
  root.style.display = 'grid';
  root.style.gap = '8px';
  const heading = document.createElement('strong');
  heading.textContent = title;
  const body = document.createElement('p');
  body.textContent = text;
  const actions = document.createElement('div');
  actions.className = 'actions';
  const controls = [{ label: action, run: open }];
  if (additional) controls.push(additional);
  for (const control of controls) {
    const button = document.createElement('button');
    button.type = 'button';
    button.className = 'small';
    button.textContent = control.label;
    button.addEventListener('click', control.run);
    actions.append(button);
  }
  root.append(heading, body, actions);
  return root;
}
