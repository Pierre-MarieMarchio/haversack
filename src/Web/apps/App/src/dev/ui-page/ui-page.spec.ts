import type { Type } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import * as ui from '@haversack/ui';
import * as icons from '@haversack/ui/icons';
import { UiPage } from './ui-page';

describe('the page of ui', () => {
  const components = Object.entries<Type<unknown>>(ui);

  it.each(components)('shows %s', async (_, component) => {
    const fixture = TestBed.createComponent(UiPage);
    await fixture.whenStable();

    expect(fixture.debugElement.query(By.directive(component))).not.toBeNull();
  });

  it.each(Object.entries(icons))('draws %s', async (_, icon) => {
    const fixture = TestBed.createComponent(UiPage);
    await fixture.whenStable();

    const drawn = fixture.debugElement.queryAll(By.directive(ui.Icon)).map((element) => (element.componentInstance as ui.Icon).icon());
    expect(drawn).toContain(icon);
  });
});
