import { TestBed } from '@angular/core/testing';
import { LimitReachedMessage } from './limit-reached-message';

describe('LimitReachedMessage', () => {
  it.each([3, 5])('says that the limit of %i active campaigns or one-shots is reached', async (limit) => {
    const fixture = TestBed.createComponent(LimitReachedMessage);
    fixture.componentRef.setInput('limit', limit);
    await fixture.whenStable();

    expect((fixture.nativeElement as HTMLElement).textContent.trim()).toBe(
      `La limite de ${String(limit)} campagnes ou one-shots actifs est atteinte. Vous ne pouvez pas en créer d'autre pour l'instant.`,
    );
  });
});
