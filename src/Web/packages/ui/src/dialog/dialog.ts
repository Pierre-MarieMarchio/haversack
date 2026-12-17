import { afterRenderEffect, ChangeDetectionStrategy, Component, ElementRef, input, model, viewChild } from '@angular/core';
import { uniqueId } from '../unique-id.ts';

/** A modal window. The native element keeps the focus inside, closes on Escape and gives the focus back. */
@Component({
  selector: 'ui-dialog',
  templateUrl: './dialog.html',
  styleUrl: './dialog.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Dialog {
  readonly heading = input.required<string>();
  readonly open = model(false);

  protected readonly headingId = uniqueId('ui-dialog');
  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dialog');

  constructor() {
    afterRenderEffect(() => {
      const dialog = this.dialog().nativeElement;
      if (this.open() === dialog.open) return;
      if (this.open()) dialog.showModal();
      else dialog.close();
    });
  }
}
