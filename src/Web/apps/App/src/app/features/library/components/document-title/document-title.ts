import { afterRenderEffect, Component, computed, ElementRef, input, output, signal, viewChild } from '@angular/core';
import { Field, FieldControl } from '@haversack/ui';
import { titleMessages, type TitleProblem } from '../../rules/title.rules';

const titleBeforeReading = $localize`Haversack`;
const fieldName = $localize`Titre`;

// A title is one line: what was pasted or dropped on several is read as one.
const onOneLine = (value: string): string => value.replaceAll('\n', ' ');

@Component({
  imports: [Field, FieldControl],
  selector: 'app-document-title',
  styleUrl: './document-title.css',
  templateUrl: './document-title.html',
})
export class DocumentTitle {
  /** Null until the document is read. */
  readonly savedTitle = input.required<string | null>();
  readonly fieldTitle = input.required<string>();
  readonly problem = input.required<TitleProblem | null>();
  readonly hasField = input.required<boolean>();
  readonly written = output<string>();
  readonly left = output();
  readonly textAsked = output();

  protected readonly titleBeforeReading = titleBeforeReading;
  protected readonly label = computed(() => (this.hasField() ? fieldName : ''));
  protected readonly error = computed(() => {
    const problem = this.problem();

    return problem === null ? undefined : titleMessages[problem];
  });
  /** As the field holds it, line breaks included: its copy gives it its height. */
  protected readonly fieldValue = signal('');
  private readonly heading = viewChild.required<ElementRef<HTMLElement>>('heading');
  private readonly field = viewChild('field', { read: ElementRef<HTMLTextAreaElement> });

  constructor() {
    // Not a binding of the value: writing over what was pasted would take away the browser's undo.
    afterRenderEffect(() => {
      const field = this.field()?.nativeElement as HTMLTextAreaElement | undefined;
      const title = this.fieldTitle();

      if (field === undefined) {
        return;
      }

      if (onOneLine(field.value) !== title) {
        field.value = title;
      }

      this.fieldValue.set(field.value);
    });
  }

  focus(): void {
    this.heading().nativeElement.focus();
  }

  isHeadingFocused(): boolean {
    return document.activeElement === this.heading().nativeElement;
  }

  // Not the key: the Enter that ends a composition breaks no line, and only the deprecated `keyCode` tells it in Safari.
  protected askForText(event: InputEvent): void {
    if (event.inputType === 'insertLineBreak') {
      event.preventDefault();
      this.textAsked.emit();
    }
  }

  protected read(event: Event): void {
    const field = event.target as HTMLTextAreaElement;
    this.fieldValue.set(field.value);
    this.written.emit(onOneLine(field.value));
  }

  protected leave(event: Event): void {
    const field = event.target as HTMLTextAreaElement;

    if (field.value.includes('\n')) {
      field.value = onOneLine(field.value);
      this.fieldValue.set(field.value);
    }

    this.left.emit();
  }
}
