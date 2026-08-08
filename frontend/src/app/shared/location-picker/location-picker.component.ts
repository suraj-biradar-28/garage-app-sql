import { AfterViewInit, Component, ElementRef, EventEmitter, Input, OnDestroy, Output, ViewChild } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Subject, debounceTime, distinctUntilChanged, switchMap, of, catchError } from 'rxjs';
import * as L from 'leaflet';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatListModule } from '@angular/material/list';
import { GeocodeResult, GeocodingService } from '../../core/services/geocoding.service';
import { GeolocationService } from '../../core/services/geolocation.service';

export interface PickedLocation {
  latitude: number;
  longitude: number;
  address?: string;
  city?: string;
  state?: string;
  postcode?: string;
}

// Leaflet's default marker icon references image paths that don't survive Angular's
// bundler by default - point them at the CDN instead of wiring up asset copying.
const DEFAULT_ICON = L.icon({
  iconUrl: 'https://unpkg.com/leaflet@1.9.4/dist/images/marker-icon.png',
  iconRetinaUrl: 'https://unpkg.com/leaflet@1.9.4/dist/images/marker-icon-2x.png',
  shadowUrl: 'https://unpkg.com/leaflet@1.9.4/dist/images/marker-shadow.png',
  iconSize: [25, 41],
  iconAnchor: [12, 41],
  popupAnchor: [1, -34],
  shadowSize: [41, 41]
});

@Component({
  selector: 'app-location-picker',
  standalone: true,
  imports: [CommonModule, FormsModule, MatFormFieldModule, MatInputModule, MatButtonModule, MatIconModule, MatListModule],
  template: `
    <div class="location-picker">
      <mat-form-field appearance="outline" class="full-width">
        <mat-label>Search for the garage's address</mat-label>
        <input matInput [(ngModel)]="searchText" (ngModelChange)="onSearchTextChange($event)" placeholder="e.g. FC Road, Pune" />
        <mat-icon matSuffix>search</mat-icon>
      </mat-form-field>

      <mat-selection-list *ngIf="results.length > 0" class="results" [multiple]="false">
        <mat-list-option *ngFor="let r of results" (click)="selectResult(r)">
          {{ r.displayName }}
        </mat-list-option>
      </mat-selection-list>

      <button mat-stroked-button type="button" class="full-width use-location-btn" (click)="useMyLocation()">
        <mat-icon>my_location</mat-icon> Use my current location
      </button>

      <div #mapContainer class="map"></div>

      <p class="hint">Drag the pin (or click the map) to fine-tune the exact spot.</p>
      <p class="coords" *ngIf="selected">
        {{ selected.latitude.toFixed(6) }}, {{ selected.longitude.toFixed(6) }}
      </p>
    </div>
  `,
  styles: [`
    .full-width { width: 100%; }
    .results { max-height: 180px; overflow-y: auto; border: 1px solid #e0e0e0; border-radius: 8px; margin-bottom: 8px; }
    .use-location-btn { margin-bottom: 12px; }
    .map { height: 280px; border-radius: 8px; overflow: hidden; }
    .hint { color: #666; font-size: 0.85em; margin-top: 6px; }
    .coords { color: #333; font-weight: 600; font-size: 0.9em; }
  `]
})
export class LocationPickerComponent implements AfterViewInit, OnDestroy {
  @ViewChild('mapContainer') mapContainer!: ElementRef<HTMLDivElement>;

  /** Optional starting point - defaults to a broad India view if not given. */
  @Input() initialLatitude = 20.5937;
  @Input() initialLongitude = 78.9629;
  @Input() initialZoom = 5;

  @Output() locationPicked = new EventEmitter<PickedLocation>();

  searchText = '';
  results: GeocodeResult[] = [];
  selected: PickedLocation | null = null;

  private map!: L.Map;
  private marker!: L.Marker;
  private searchText$ = new Subject<string>();

  constructor(
    private geocoding: GeocodingService,
    private geo: GeolocationService
  ) {}

  ngAfterViewInit(): void {
    this.map = L.map(this.mapContainer.nativeElement).setView([this.initialLatitude, this.initialLongitude], this.initialZoom);

    L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
      attribution: '&copy; OpenStreetMap contributors',
      maxZoom: 19
    }).addTo(this.map);

    this.marker = L.marker([this.initialLatitude, this.initialLongitude], { icon: DEFAULT_ICON, draggable: true }).addTo(this.map);

    this.marker.on('dragend', () => {
      const pos = this.marker.getLatLng();
      this.applyLocationFromDrag(pos.lat, pos.lng);
    });

    this.map.on('click', (e: L.LeafletMouseEvent) => {
      this.marker.setLatLng(e.latlng);
      this.applyLocationFromDrag(e.latlng.lat, e.latlng.lng);
    });

    this.searchText$.pipe(
      debounceTime(500),
      distinctUntilChanged(),
      switchMap(query => {
        if (!query || query.trim().length < 3) return of([] as GeocodeResult[]);
        return this.geocoding.search(query).pipe(catchError(() => of([] as GeocodeResult[])));
      })
    ).subscribe(results => (this.results = results));
  }

  ngOnDestroy(): void {
    this.map?.remove();
  }

  onSearchTextChange(value: string): void {
    this.searchText$.next(value);
  }

  selectResult(r: GeocodeResult): void {
    this.results = [];
    this.searchText = r.displayName;
    this.marker.setLatLng([r.latitude, r.longitude]);
    this.map.setView([r.latitude, r.longitude], 16);
    this.selected = { latitude: r.latitude, longitude: r.longitude, address: r.displayName, city: r.city, state: r.state, postcode: r.postcode };
    this.locationPicked.emit(this.selected);
  }

  useMyLocation(): void {
    this.geo.getCurrentPosition().subscribe({
      next: coords => {
        this.marker.setLatLng([coords.latitude, coords.longitude]);
        this.map.setView([coords.latitude, coords.longitude], 16);
        this.applyLocationFromDrag(coords.latitude, coords.longitude);
      },
      error: () => alert('Could not get your current location - check location permissions.')
    });
  }

  /** After a drag/click/current-location action, reverse-geocode to fill in address + city/state/postcode. */
  private applyLocationFromDrag(latitude: number, longitude: number): void {
    // Emit coordinates immediately so the form isn't blocked waiting on the network call.
    this.selected = { latitude, longitude };
    this.locationPicked.emit(this.selected);

    this.geocoding.reverseGeocode(latitude, longitude).subscribe({
      next: result => {
        this.searchText = result.displayName;
        this.selected = { latitude, longitude, address: result.displayName, city: result.city, state: result.state, postcode: result.postcode };
        this.locationPicked.emit(this.selected);
      },
      error: () => {} // non-critical - coordinates are already emitted
    });
  }
}
