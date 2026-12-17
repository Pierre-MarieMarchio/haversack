import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Notifications, type NotificationItem } from '../index.ts';

@Component({
  imports: [Notifications],
  template: `<button id="before">Avant</button><ui-notifications [notifications]="notifications()" dismissLabel="Fermer" (dismissed)="dismiss($event)" />`,
})
class Host {
  readonly notifications = signal<readonly NotificationItem[]>([]);
  readonly dismissed = signal('');

  dismiss(id: string): void {
    this.dismissed.set(id);
    this.notifications.update((shown) => shown.filter((notification) => notification.id !== id));
  }
}

describe('Notifications', () => {
  it('announces a message in a region that was there before it', async () => {
    const fixture = TestBed.createComponent(Host);
    await fixture.whenStable();
    const region = (fixture.nativeElement as HTMLElement).querySelector('[role="status"]');
    expect(region?.textContent).toBe('');

    fixture.componentInstance.notifications.set([{ id: 'saved', text: 'Campagne créée.' }]);
    await fixture.whenStable();

    expect(region?.querySelector('p')?.textContent).toBe('Campagne créée.');
  });

  it('says which message to take away', async () => {
    const fixture = TestBed.createComponent(Host);
    fixture.componentInstance.notifications.set([
      { id: 'saved', text: 'Campagne créée.' },
      { id: 'moved', text: 'Document déplacé.' },
    ]);
    await fixture.whenStable();

    (fixture.nativeElement as HTMLElement).querySelectorAll<HTMLElement>('ui-notifications button')[1]?.click();

    expect(fixture.componentInstance.dismissed()).toBe('moved');
  });

  it('keeps the place of a keyboard: the next message, then where the person was', async () => {
    const fixture = TestBed.createComponent(Host);
    fixture.componentInstance.notifications.set([
      { id: 'saved', text: 'Campagne créée.' },
      { id: 'moved', text: 'Document déplacé.' },
    ]);
    await fixture.whenStable();
    const page = fixture.nativeElement as HTMLElement;
    const buttons = [...page.querySelectorAll<HTMLElement>('ui-notifications button')];
    const before = page.querySelector<HTMLElement>('#before');
    before?.focus();
    buttons[0]?.focus();

    buttons[0]?.click();
    await fixture.whenStable();
    expect(document.activeElement).toBe(buttons[1]);

    buttons[1]?.click();
    await fixture.whenStable();
    expect(document.activeElement).toBe(before);
  });
});
