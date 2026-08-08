import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

export interface GeocodeResult {
  displayName: string;
  latitude: number;
  longitude: number;
  city?: string;
  state?: string;
  postcode?: string;
}

/**
 * Wraps OpenStreetMap's Nominatim geocoding API - free and keyless, unlike
 * Google's Geocoding/Places APIs which need billing set up. Good enough for
 * "type an address, get coordinates" in a local-dev/demo app. Nominatim's
 * usage policy caps this at ~1 request/second and asks for light,
 * non-commercial use - the location picker component debounces input so it
 * comfortably stays under that. Swap this service for a Google Maps
 * Geocoding-backed implementation later if you need production-scale usage;
 * nothing else in the app needs to change since components only depend on
 * this interface.
 */
@Injectable({ providedIn: 'root' })
export class GeocodingService {
  private readonly baseUrl = 'https://nominatim.openstreetmap.org';

  constructor(private http: HttpClient) {}

  /** Address text -> list of candidate matches with coordinates and structured address parts. */
  search(query: string): Observable<GeocodeResult[]> {
    const url = `${this.baseUrl}/search?format=json&addressdetails=1&q=${encodeURIComponent(query)}&limit=5`;
    return new Observable(observer => {
      this.http.get<any[]>(url).subscribe({
        next: results => {
          observer.next(results.map(r => this.toGeocodeResult(r)));
          observer.complete();
        },
        error: err => observer.error(err)
      });
    });
  }

  /** Coordinates -> a human-readable address (and structured parts), used after the pin is dragged. */
  reverseGeocode(latitude: number, longitude: number): Observable<GeocodeResult> {
    const url = `${this.baseUrl}/reverse?format=json&addressdetails=1&lat=${latitude}&lon=${longitude}`;
    return new Observable(observer => {
      this.http.get<any>(url).subscribe({
        next: result => {
          observer.next(this.toGeocodeResult(result));
          observer.complete();
        },
        error: err => observer.error(err)
      });
    });
  }

  private toGeocodeResult(r: any): GeocodeResult {
    const addr = r.address ?? {};
    return {
      displayName: r.display_name,
      latitude: parseFloat(r.lat),
      longitude: parseFloat(r.lon),
      city: addr.city ?? addr.town ?? addr.village ?? addr.county,
      state: addr.state,
      postcode: addr.postcode
    };
  }
}
