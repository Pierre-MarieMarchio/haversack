import {
  afterNextRender,
  Component,
  DestroyRef,
  ElementRef,
  inject,
  Injector,
  input,
  signal,
  viewChild,
} from '@angular/core';
import { form, FormField, FormRoot, required, validate, type FieldTree, type SchemaPath } from '@angular/forms/signals';
import { Button, Field, FieldControl } from '@haversack/ui';
import type { SpaceDraft, SpaceType } from '../../models/space.model';

const nameMissing = $localize`Donnez un nom à votre campagne pour continuer.`;
const shortTextTooLong = $localize`100 caractères au plus.`;
const longTextTooLong = $localize`1 000 caractères au plus.`;

interface SpaceEntry {
  name: string;
  description: string;
  gameSystem: string;
  type: SpaceType;
}

@Component({
  imports: [Button, Field, FieldControl, FormField, FormRoot],
  selector: 'app-space-form',
  styleUrl: './space-form.css',
  templateUrl: './space-form.html',
})
export class SpaceForm {
  readonly save = input.required<(draft: SpaceDraft) => Promise<void>>();

  private readonly sendBlock = viewChild.required<ElementRef<HTMLElement>>('sendBlock');
  private readonly destroyRef = inject(DestroyRef);
  private readonly injector = inject(Injector);
  private readonly entry = signal<SpaceEntry>({ name: '', description: '', gameSystem: '', type: 'CAMPAIGN' });
  protected readonly spaceForm = form(
    this.entry,
    (path) => {
      required(path.name, { message: nameMissing });
      validate(path.name, ({ value }) => (value().trim() === '' ? { kind: 'blank', message: nameMissing } : undefined));
      atMost(path.name, 100, shortTextTooLong);
      atMost(path.description, 1000, longTextTooLong);
      atMost(path.gameSystem, 100, shortTextTooLong);
    },
    {
      submission: {
        action: async () => {
          await this.save()(this.draft());
          this.revealSendBlock();
        },
        onInvalid: (root) => {
          root().errorSummary()[0]?.fieldTree().focusBoundControl();
        },
      },
    },
  );

  constructor() {
    // The autofocus attribute is refused by the lint.
    afterNextRender(() => {
      this.spaceForm.name().focusBoundControl();
    });
  }

  // What a send that stayed here has to say sits by the button, which a short window leaves below its edge.
  private revealSendBlock(): void {
    if (this.destroyRef.destroyed) {
      return;
    }

    afterNextRender(
      () => {
        this.sendBlock().nativeElement.scrollIntoView({ block: 'nearest' });
      },
      { injector: this.injector },
    );
  }

  protected errorOf(field: FieldTree<string>): string | undefined {
    return field().touched() ? field().errors()[0]?.message : undefined;
  }

  private draft(): SpaceDraft {
    const { name, description, gameSystem, type } = this.entry();
    return { name: name.trim(), description: textOrNull(description), gameSystem: textOrNull(gameSystem), type };
  }
}

// Not maxLength: it sets the native attribute, which cuts the input short without a word.
function atMost(path: SchemaPath<string>, length: number, message: string): void {
  validate(path, ({ value }) => (value().trim().length > length ? { kind: 'tooLong', message } : undefined));
}

function textOrNull(text: string): string | null {
  return text.trim() || null;
}
