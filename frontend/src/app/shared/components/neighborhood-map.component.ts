import { AfterViewInit, Component, ElementRef, OnDestroy, input, viewChild } from '@angular/core';
import * as L from 'leaflet';

const NEIGHBORHOOD_COORDS: Record<string, [number, number]> = {
  bole: [8.995, 38.786],
  kazanchis: [9.015, 38.768],
  megenagna: [9.020, 38.802],
  cmc: [9.026, 38.855],
  ayat: [9.022, 38.878],
  summit: [9.005, 38.862],
  piassa: [9.035, 38.752],
  merkato: [9.030, 38.738],
  saris: [8.958, 38.765],
  lebu: [8.955, 38.728],
  sarbet: [8.998, 38.742],
  'old airport': [8.988, 38.732],
  mexico: [9.010, 38.746]
};

@Component({
  selector: 'app-neighborhood-map',
  standalone: true,
  template: `
    <div class="map-block">
      <div class="map-header">
        <h3>Neighborhood Area — {{ neighborhood() }}</h3>
        <a [href]="googleMapsUrl()" target="_blank" rel="noopener noreferrer" class="ah-btn ah-btn-outline">
          Open in Google Maps
        </a>
      </div>
      <div #mapEl class="map-canvas" aria-label="Addis Ababa neighborhood map"></div>
      <p class="map-note">Approximate neighborhood area shown for privacy.</p>
    </div>
  `,
  styles: [`
    .map-block { margin-top: var(--ah-space-4); display: flex; flex-direction: column; gap: var(--ah-space-2); }
    .map-header { display: flex; justify-content: space-between; align-items: center; gap: var(--ah-space-2); flex-wrap: wrap; }
    .map-header h3 { margin: 0; }
    .map-canvas { height: 280px; width: 100%; border-radius: var(--ah-radius-md); border: 1px solid var(--ah-border); z-index: 1; }
    .map-note { margin: 0; font-size: 0.8rem; color: var(--ah-text-muted); }
  `]
})
export class NeighborhoodMapComponent implements AfterViewInit, OnDestroy {
  readonly neighborhood = input.required<string>();
  private readonly mapEl = viewChild.required<ElementRef<HTMLDivElement>>('mapEl');
  private map: L.Map | null = null;

  private getCenter(): [number, number] {
    const key = this.neighborhood().trim().toLowerCase();
    return NEIGHBORHOOD_COORDS[key] ?? [9.0192, 38.7525]; // Addis Ababa center fallback
  }

  googleMapsUrl(): string {
    const [lat, lng] = this.getCenter();
    return `https://www.google.com/maps/search/?api=1&query=${lat},${lng}`;
  }

  ngAfterViewInit(): void {
    const center = this.getCenter();
    this.map = L.map(this.mapEl().nativeElement, {
      center,
      zoom: 14,
      scrollWheelZoom: false
    });

    L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
      attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors',
      maxZoom: 18
    }).addTo(this.map);

    L.circle(center, {
      radius: 450,
      color: '#a67c37',
      fillColor: '#d4af6a',
      fillOpacity: 0.2,
      weight: 2
    }).addTo(this.map).bindPopup(`${this.neighborhood()}, Addis Ababa`);
  }

  ngOnDestroy(): void {
    this.map?.remove();
    this.map = null;
  }
}
