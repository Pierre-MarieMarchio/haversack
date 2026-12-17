import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Notifications, type NotificationItem } from '../index.ts';

@Component({
  imports: [Notifications],
  template: `<ui-notifications [notifications]="notifications()" dismissLabel="Fermer" (dismissed)="dismissed.set($event)" />`,
})
class Host {
  readonly notifications = signal<readonly NotificationItem[]>([]);
  readonly dismissed = signal('');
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

    (fixture.nativeElement as HTMLElement).querySelectorAll('button')[1]?.click();

    expect(fixture.componentInstance.dismissed()).toBe('moved');
  });
});
