import { onTestFinished, vi } from 'vitest';

// jsdom lays nothing out, so its elements have no scrollIntoView to spy on.
export function stubScrollIntoView() {
  const scrollIntoView = vi.fn<Element['scrollIntoView']>();
  Element.prototype.scrollIntoView = scrollIntoView;
  onTestFinished(() => {
    Reflect.deleteProperty(Element.prototype, 'scrollIntoView');
  });
  return scrollIntoView;
}
