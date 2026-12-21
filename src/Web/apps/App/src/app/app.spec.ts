import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { TestBed } from '@angular/core/testing';
import { routes } from './app.routes';
import { Welcome } from './pages/welcome/welcome';

describe('the routes of the app', () => {
  it('open on the welcome page', async () => {
    TestBed.configureTestingModule({ providers: [provideRouter(routes)] });

    const harness = await RouterTestingHarness.create('/');

    expect(harness.routeDebugElement?.componentInstance).toBeInstanceOf(Welcome);
  });
});
