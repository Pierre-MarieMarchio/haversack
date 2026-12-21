import { TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { Button } from '@haversack/ui';
import { Welcome } from './welcome';

describe('Welcome', () => {
  it('offers its action in the shared button', async () => {
    const fixture = TestBed.createComponent(Welcome);
    await fixture.whenStable();

    const button = fixture.debugElement.query(By.directive(Button));
    expect((button.nativeElement as HTMLButtonElement).textContent).toBe('Commencer sans compte');
  });
});
