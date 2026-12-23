import { Component, DestroyRef, effect, inject, input, output, signal, untracked } from '@angular/core';
import { form, FormField, FormRoot, required, validate, type FieldTree } from '@angular/forms/signals';
import { Button, Dialog, Field, FieldControl, Message } from '@haversack/ui';
import type { CreatedDocument } from '../../models/document.model';
import type { Folder } from '../../models/folder.model';
import { NewDocumentStore } from '../../stores/new-document.store';

const titleMissing = $localize`Donnez un titre à votre document pour continuer.`;
const titleTooLong = $localize`500 caractères au plus.`;

@Component({
  imports: [Button, Dialog, Field, FieldControl, FormField, FormRoot, Message],
  selector: 'app-new-document',
  styleUrl: './new-document.css',
  templateUrl: './new-document.html',
})
export class NewDocument {
  readonly spaceId = input.required<string>();
  readonly folder = input.required<Folder>();
  readonly created = output<CreatedDocument>();

  protected readonly store = inject(NewDocumentStore);
  protected readonly isOpen = signal(false);
  private readonly destroyRef = inject(DestroyRef);

  private readonly entry = signal({ title: '' });
  protected readonly documentForm = form(
    this.entry,
    (path) => {
      required(path.title, { message: titleMissing });
      validate(path.title, ({ value }) => (value().trim() === '' ? { kind: 'blank', message: titleMissing } : undefined));
      // Not maxLength: it sets the native attribute, which cuts the input short without a word.
      validate(path.title, ({ value }) =>
        value().trim().length > 500 ? { kind: 'tooLong', message: titleTooLong } : undefined,
      );
    },
    {
      submission: {
        // Not awaited: the form would refuse the sends of a new opening while an earlier one is still under way.
        action: () => {
          void this.send();
          return Promise.resolve(undefined);
        },
        onInvalid: (root) => {
          root().errorSummary()[0]?.fieldTree().focusBoundControl();
        },
      },
    },
  );

  constructor() {
    // This window can be made after an opening, once its folder is there again: that one is not for it.
    const openingBefore = this.store.opening();

    effect(() => {
      if (this.store.opening() !== openingBefore) {
        untracked(() => {
          this.showForm();
        });
      }
    });
  }

  protected errorOf(field: FieldTree<string>): string | undefined {
    return field().touched() ? field().errors()[0]?.message : undefined;
  }

  private showForm(): void {
    this.documentForm().reset({ title: this.store.initialTitle() });
    this.isOpen.set(true);
  }

  private async send(): Promise<void> {
    const { id: folderId } = this.folder();
    const opening = this.store.opening();

    const outcome = await this.store.create(this.spaceId(), folderId, this.entry().title.trim());

    if (outcome?.status !== 'created' || this.destroyRef.destroyed) {
      return;
    }

    const isAwaited = this.isOpen() && this.store.opening() === opening;

    // Left open, the window would offer to send again what is already created.
    if (isAwaited) {
      this.isOpen.set(false);
    }

    this.created.emit({ documentId: outcome.documentId, folderId, isAwaited });
  }
}
