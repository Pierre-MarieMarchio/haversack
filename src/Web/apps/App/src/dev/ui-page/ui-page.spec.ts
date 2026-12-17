import type { Type } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import * as ui from '@haversack/ui';
import { UiPage } from './ui-page';

describe('the page of ui', () => {
  const components = Object.entries<Type<unknown>>(ui);

  it.each(components)('shows %s', async (_, component) => {
    const fixture = TestBed.createComponent(UiPage);
    await fixture.whenStable();

    expect(fixture.debugElement.query(By.directive(component))).not.toBeNull();
  });
});
