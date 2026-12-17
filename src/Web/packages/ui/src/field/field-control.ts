import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { Field } from './field.ts';

@Component({
  selector: 'input[uiControl], textarea[uiControl], select[uiControl]',
  template: '<ng-content />',
  styleUrl: './field-control.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    '[id]': 'field.controlId',
    '[attr.aria-describedby]': 'field.describedBy()',
    '[attr.aria-invalid]': 'field.isInvalid() || null',
  },
})
export class FieldControl {
  protected readonly field = inject(Field);
}
