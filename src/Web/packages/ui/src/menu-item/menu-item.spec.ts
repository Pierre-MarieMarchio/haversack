import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { checkIcon } from '../icon/icons.ts';
import { Icon, MenuItem } from '../index.ts';
import { By } from '@angular/platform-browser';

@Component({
  imports: [MenuItem],
  template: '<button uiMenuItem [isChecked]="isChecked()">Titre 1 <span>#</span></button>',
})
class Host {
  readonly isChecked = signal(false);
}

async function render() {
  const fixture = TestBed.createComponent(Host);
  await fixture.whenStable();
  const item = (fixture.nativeElement as HTMLElement).querySelector('button');
  if (!item) throw new Error('The item is not rendered.');
  return { fixture, item };
}

describe('MenuItem', () => {
  it('is a choice of a menu, reached by the arrows of the menu and not by Tab', async () => {
    const { item } = await render();

    expect(item.getAttribute('role')).toBe('menuitemradio');
    expect(item.getAttribute('tabindex')).toBe('-1');
    expect(item.getAttribute('type')).toBe('button');
  });

  it('says whether it is the current choice', async () => {
    const { fixture, item } = await render();
    expect(item.getAttribute('aria-checked')).toBe('false');

    fixture.componentInstance.isChecked.set(true);
    await fixture.whenStable();

    expect(item.getAttribute('aria-checked')).toBe('true');
  });

  it('keeps the room of its check mark, checked or not, before what it is given', async () => {
    const { fixture, item } = await render();

    const mark = fixture.debugElement.query(By.directive(Icon));

    expect((mark.componentInstance as Icon).icon()).toBe(checkIcon);
    expect(item.firstElementChild).toBe(mark.nativeElement);
    expect(item.textContent.trim()).toBe('Titre 1 #');
  });
});
