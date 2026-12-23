import { Component, input } from '@angular/core';

@Component({
  selector: 'app-limit-reached-message',
  template: `<ng-container i18n
    >La limite de {{ limit() }} campagnes ou one-shots actifs est atteinte. Vous ne pouvez pas en créer d'autre pour
    l'instant.</ng-container
  >`,
})
export class LimitReachedMessage {
  readonly limit = input.required<number>();
}
