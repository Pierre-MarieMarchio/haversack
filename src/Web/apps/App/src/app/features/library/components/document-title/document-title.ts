import { Component, computed, ElementRef, input, output, viewChild } from '@angular/core';
import { Field, FieldControl } from '@haversack/ui';
import { titleMessages, type TitleProblem } from '../../rules/title.rules';

const titleBeforeReading = $localize`Haversack`;
const fieldName = $localize`Titre`;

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
  private readonly heading = viewChild.required<ElementRef<HTMLElement>>('heading');

  focus(): void {
    this.heading().nativeElement.focus();
  }

  isHeadingFocused(): boolean {
    return document.activeElement === this.heading().nativeElement;
  }

  protected askForText(event: KeyboardEvent): void {
    if (event.key === 'Enter' && !event.isComposing) {
      event.preventDefault();
      this.textAsked.emit();
    }
  }

  protected read(event: Event): void {
    const field = event.target as HTMLTextAreaElement;

    // A title holds on one line, whatever was pasted or dropped in it.
    if (field.value.includes('\n')) {
      const { selectionStart, selectionEnd } = field;
      field.value = field.value.replaceAll('\n', ' ');
      field.setSelectionRange(selectionStart, selectionEnd);
    }

    this.written.emit(field.value);
  }
}
