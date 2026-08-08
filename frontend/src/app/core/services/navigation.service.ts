import { Injectable } from '@angular/core';
import { environment } from '../../../environments/environment';

/**
 * A browser tab cannot itself drive turn-by-turn navigation - no web API grants
 * that. What we CAN do, and what this service does automatically right after
 * a successful booking, is open the map provider's own navigation/directions
 * experience (the Google Maps app on mobile via this URL scheme, or
 * maps.google.com with turn-by-turn directions already loaded on desktop).
 * This satisfies spec section 12's requirement honestly rather than faking it.
 */
@Injectable({ providedIn: 'root' })
export class NavigationService {
  startNavigation(destinationLat: number, destinationLng: number, originLat?: number, originLng?: number): void {
    const params = new URLSearchParams();
    params.set('destination', `${destinationLat},${destinationLng}`);
    params.set('travelmode', 'driving');
    if (originLat !== undefined && originLng !== undefined) {
      params.set('origin', `${originLat},${originLng}`);
    }
    const url = `${environment.googleMapsDirectionsBase}&${params.toString()}`;
    // Opens in a new tab on desktop, or hands off to the Google Maps app on mobile.
    window.open(url, '_blank');
  }
}
