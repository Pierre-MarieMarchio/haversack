import { DOCUMENT } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { PageReload } from './page-reload';

describe('PageReload', () => {
  it('loads the page again from the server', () => {
    const reload = vi.fn<() => void>();
    TestBed.configureTestingModule({
      providers: [{ provide: DOCUMENT, useValue: { location: { reload } } }],
    });

    TestBed.inject(PageReload).reload();

    expect(reload).toHaveBeenCalledOnce();
  });
});
