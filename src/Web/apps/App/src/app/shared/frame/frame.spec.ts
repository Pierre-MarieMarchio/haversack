import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Frame } from './frame';

@Component({ imports: [Frame], template: '<app-frame><p>Inside</p></app-frame>' })
class Host {}

describe('Frame', () => {
  it('holds the content of a screen in its main landmark', async () => {
    const fixture = TestBed.createComponent(Host);
    await fixture.whenStable();

    const main = (fixture.nativeElement as HTMLElement).querySelector('main');
    expect(main?.textContent).toBe('Inside');
  });
});
