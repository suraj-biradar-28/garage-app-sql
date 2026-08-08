import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';

export interface Coords {
  latitude: number;
  longitude: number;
}

@Injectable({ providedIn: 'root' })
export class GeolocationService {
  /** One-shot current position. */
  getCurrentPosition(): Observable<Coords> {
    return new Observable(observer => {
      if (!('geolocation' in navigator)) {
        observer.error(new Error('Geolocation is not supported by this browser.'));
        return;
      }
      navigator.geolocation.getCurrentPosition(
        pos => {
          observer.next({ latitude: pos.coords.latitude, longitude: pos.coords.longitude });
          observer.complete();
        },
        err => observer.error(err),
        { enableHighAccuracy: true, timeout: 10000, maximumAge: 0 }
      );
    });
  }

  /** Continuous stream - used while a booking is ON_THE_WAY, to detect arrival. */
  watchPosition(): Observable<Coords> {
    return new Observable(observer => {
      if (!('geolocation' in navigator)) {
        observer.error(new Error('Geolocation is not supported by this browser.'));
        return () => {};
      }
      const watchId = navigator.geolocation.watchPosition(
        pos => observer.next({ latitude: pos.coords.latitude, longitude: pos.coords.longitude }),
        err => observer.error(err),
        { enableHighAccuracy: true, maximumAge: 5000 }
      );
      return () => navigator.geolocation.clearWatch(watchId);
    });
  }
}
