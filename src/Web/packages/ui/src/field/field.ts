import { booleanAttribute, Component, computed, input } from '@angular/core';
import { uniqueId } from '../unique-id.ts';

/** Gives a native control its label, its hint and its error. The control carries `uiControl`. */
@Component({
  selector: 'ui-field',
  templateUrl: './field.html',
  styleUrl: './field.css',
  host: { '[attr.data-layout]': 'layout()' },
})
export class Field {
  readonly label = input.required<string>();
  /** For a control whose place already says what it is: the label stays, for a screen reader alone. */
  readonly isLabelHidden = input(false, { transform: booleanAttribute });
  readonly hint = input<string>();
  readonly error = input<string>();

  /** "inline" puts the label after the control, as for a checkbox or a switch. */
  readonly layout = input<'stacked' | 'inline'>('stacked');

  readonly controlId = uniqueId('ui-control');
  protected readonly hintId = `${this.controlId}-hint`;
  protected readonly errorId = `${this.controlId}-error`;

  readonly isInvalid = computed(() => Boolean(this.error()));
  readonly describedBy = computed(() => {
    const ids = [this.hint() && this.hintId, this.error() && this.errorId].filter(Boolean);
    return ids.length > 0 ? ids.join(' ') : null;
  });
}
