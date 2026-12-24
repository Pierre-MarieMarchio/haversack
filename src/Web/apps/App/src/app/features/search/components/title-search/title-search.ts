import { NgTemplateOutlet } from '@angular/common';
import {
  afterNextRender,
  Component,
  computed,
  DestroyRef,
  effect,
  ElementRef,
  inject,
  Injector,
  input,
  linkedSignal,
  LOCALE_ID,
  output,
  untracked,
  viewChild,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { Button, Card, EmptyState, Field, FieldControl, Loading } from '@haversack/ui';
import { longDate } from '../../../../core/dates/rules/date.rules';
import { SearchStore } from '../../stores/search.store';

const pauseInMilliseconds = 250;
// The API's limit, counted as it counts: in UTF-16 units, without the spaces at the edges.
const longestText = 100;

const textTooLong = $localize`100 caractères au plus.`;
const noTitleMatches = $localize`Aucun titre ne correspond`;
const searchFailed = $localize`La recherche ne répond pas. Vous pouvez retrouver vos documents par les dossiers.`;

@Component({
  imports: [Button, Card, EmptyState, Field, FieldControl, Loading, NgTemplateOutlet, RouterLink],
  selector: 'app-title-search',
  styleUrl: './title-search.css',
  templateUrl: './title-search.html',
})
export class TitleSearch {
  /** Null while there is no space to search: the screen then shows its content alone. */
  readonly spaceId = input.required<string | null>();
  readonly canCreate = input.required<boolean>();
  readonly documentLink = input.required<(spaceId: string, documentId: string) => string[]>();
  readonly createAsked = output<string>();
  readonly resultChosen = output<string>();
  readonly foldersAsked = output();

  protected readonly store = inject(SearchStore);
  protected readonly noTitleMatches = noTitleMatches;
  protected readonly searchFailed = searchFailed;
  private readonly locale = inject(LOCALE_ID);
  private readonly injector = inject(Injector);
  private readonly bar = viewChild<unknown, ElementRef<HTMLInputElement>>('bar', { read: ElementRef });
  private readonly zone = viewChild<unknown, ElementRef<HTMLElement>>('zone', { read: ElementRef });
  private readonly zoneTitle = viewChild<ElementRef<HTMLElement>>('zoneTitle');
  private pause: ReturnType<typeof setTimeout> | undefined;

  protected readonly text = linkedSignal({ source: this.spaceId, computation: () => '' });
  private readonly searched = computed(() => this.text().trim());
  protected readonly lengthError = computed(() => (this.searched().length > longestText ? textTooLong : undefined));
  protected readonly results = computed(() =>
    this.store.entities().map((result) => ({ ...result, day: longDate(result.lastChangedAt, this.locale) })),
  );

  constructor() {
    effect(() => {
      this.spaceId();
      untracked(() => {
        clearTimeout(this.pause);
        this.store.clear();
      });
    });
    inject(DestroyRef).onDestroy(() => {
      clearTimeout(this.pause);
    });
  }

  /** What is shown may no longer hold: a document was created or renamed since. */
  async searchAgain(): Promise<void> {
    const spaceId = this.spaceId();

    if (spaceId === null) {
      return;
    }

    // The zone renders twice: as the search is sent again, then with its answer.
    this.keepFocusThroughNextRender();
    await this.store.refresh(spaceId);
    this.keepFocusThroughNextRender();
  }

  protected readBar(event: Event): void {
    this.type((event.target as HTMLInputElement).value);
  }

  protected send(): void {
    clearTimeout(this.pause);
    const spaceId = this.spaceId();
    const text = this.searched();

    if (spaceId !== null && text !== '' && text.length <= longestText) {
      void this.store.search(spaceId, text);
    }
  }

  protected erase(): void {
    this.type('');
    this.focusBar();
  }

  protected close(): void {
    this.shut();
    this.focusBar();
  }

  protected closeOnEscape(event: Event): void {
    // A browser empties a search field on Escape.
    event.preventDefault();
    this.close();
  }

  protected choose(event: MouseEvent, documentId: string): void {
    // With a modifier, the browser opens the document aside and this screen stays as it is.
    if (!event.ctrlKey && !event.metaKey && !event.shiftKey && !event.altKey) {
      this.shut();
      this.resultChosen.emit(documentId);
    }
  }

  protected retry(spaceId: string): void {
    // The button leaves the page with its message, and would take the focus with it.
    this.zoneTitle()?.nativeElement.focus();
    void this.store.search(spaceId, this.store.shownText());
  }

  protected askForFolders(): void {
    this.shut();
    this.foldersAsked.emit();
  }

  private type(text: string): void {
    this.text.set(text);
    clearTimeout(this.pause);

    if (this.searched() === '') {
      this.store.clear();
      return;
    }

    this.pause = setTimeout(() => {
      this.send();
    }, pauseInMilliseconds);
  }

  /** A pause still under way would open the zone again. */
  private shut(): void {
    clearTimeout(this.pause);
    this.store.close();
  }

  /** A browser drops the focus of an element that leaves the page, and of one only moved within its list. */
  private keepFocusThroughNextRender(): void {
    const held = document.activeElement;

    if (!(held instanceof HTMLElement) || !this.zone()?.nativeElement.contains(held)) {
      return;
    }

    afterNextRender(
      () => {
        if (document.activeElement === document.body) {
          (held.isConnected ? held : this.zoneTitle()?.nativeElement)?.focus();
        }
      },
      { injector: this.injector },
    );
  }

  private focusBar(): void {
    this.bar()?.nativeElement.focus();
  }
}
