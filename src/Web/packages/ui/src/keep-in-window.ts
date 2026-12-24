/** Moves a box placed beside its anchor back within the window. Its CSS adds `--_shift` to `left`. */
export function keepInWindow(box: HTMLElement): void {
  box.style.removeProperty('--_shift');
  const { left, right } = box.getBoundingClientRect();
  const pastRight = Math.max(right - box.ownerDocument.documentElement.clientWidth, 0);
  // Whole pixels, outwards: a box snapped to a fraction past the edge would still scroll the page.
  box.style.setProperty('--_shift', `${String(Math.ceil(Math.max(-left, 0)) - Math.ceil(pastRight))}px`);
}
