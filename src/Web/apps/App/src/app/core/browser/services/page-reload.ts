import { DOCUMENT, inject, Service } from '@angular/core';

@Service()
export class PageReload {
  private readonly document = inject(DOCUMENT);

  reload(): void {
    this.document.location.reload();
  }
}
