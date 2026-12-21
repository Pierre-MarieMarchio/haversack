import { SignedInMarker, signedInMarkerKey } from './signed-in-marker';

function anotherTabChanges(key: string | null, newValue: string | null): void {
  window.dispatchEvent(new StorageEvent('storage', { key, newValue, storageArea: localStorage }));
}

describe('SignedInMarker', () => {
  let marker: SignedInMarker;

  beforeEach(() => {
    localStorage.clear();
    marker = new SignedInMarker();
  });

  it('is absent until a sign-in sets it', () => {
    expect(marker.has()).toBe(false);

    marker.set();

    expect(marker.has()).toBe(true);
  });

  it('is gone once cleared', () => {
    marker.set();

    marker.clear();

    expect(marker.has()).toBe(false);
  });

  it('lives in localStorage under its own key, where another tab sees it', () => {
    marker.set();

    expect(localStorage.getItem(signedInMarkerKey)).not.toBeNull();
  });

  describe('when another tab removes it', () => {
    it('tells its listener', () => {
      const listener = vi.fn();
      marker.onCleared(listener);

      anotherTabChanges(signedInMarkerKey, null);

      expect(listener).toHaveBeenCalledTimes(1);
    });

    it('ignores a change to another key', () => {
      const listener = vi.fn();
      marker.onCleared(listener);

      anotherTabChanges('haversack.other', null);

      expect(listener).not.toHaveBeenCalled();
    });

    it('ignores another tab setting it', () => {
      const listener = vi.fn();
      marker.onCleared(listener);

      anotherTabChanges(signedInMarkerKey, '1');

      expect(listener).not.toHaveBeenCalled();
    });

    it('stops telling a listener that unsubscribed', () => {
      const listener = vi.fn();
      const stop = marker.onCleared(listener);
      stop();

      anotherTabChanges(signedInMarkerKey, null);

      expect(listener).not.toHaveBeenCalled();
    });
  });
});
