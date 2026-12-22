export const signedInMarkerKey = 'haversack.signedIn';

/** R-LOC-03: the refresh token is an HttpOnly cookie, so only this marker tells the App that an account signed in here. */
export class SignedInMarker {
  has(): boolean {
    return localStorage.getItem(signedInMarkerKey) !== null;
  }

  set(): void {
    localStorage.setItem(signedInMarkerKey, '1');
  }

  clear(): void {
    localStorage.removeItem(signedInMarkerKey);
  }

  /** The browser tells the other tabs of a change, never the one that made it. */
  onCleared(listener: () => void): () => void {
    function onStorage(event: StorageEvent): void {
      if (event.key === signedInMarkerKey && event.newValue === null) {
        listener();
      }
    }

    window.addEventListener('storage', onStorage);

    return () => {
      window.removeEventListener('storage', onStorage);
    };
  }
}
