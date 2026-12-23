import { Component, signal } from '@angular/core';
import { Button, Dialog } from '@haversack/ui';

@Component({
  imports: [Button, Dialog],
  selector: 'app-leave-dialog',
  templateUrl: './leave-dialog.html',
})
export class LeaveDialog {
  readonly isAsking = signal(false);
  private settle: ((isLeaving: boolean) => void) | undefined;

  /** Resolves to whether to leave. Asked again while open, only the last question gets the answer. */
  ask(): Promise<boolean> {
    this.isAsking.set(true);

    return new Promise((resolve) => (this.settle = resolve));
  }

  leave(): void {
    this.answer(true);
  }

  protected stay(): void {
    this.answer(false);
  }

  private answer(isLeaving: boolean): void {
    this.isAsking.set(false);
    this.settle?.(isLeaving);
  }
}
