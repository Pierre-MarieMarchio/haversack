import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { TestBed } from '@angular/core/testing';
import { routes } from './app.routes';
import { Home } from './pages/home/home';

describe('the routes of the app', () => {
  it('open on the home page', async () => {
    TestBed.configureTestingModule({ providers: [provideRouter(routes)] });

    const harness = await RouterTestingHarness.create('/');

    expect(harness.routeDebugElement?.componentInstance).toBeInstanceOf(Home);
  });
});
