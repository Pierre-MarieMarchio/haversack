import {
  afterNextRender,
  afterRenderEffect,
  Component,
  computed,
  effect,
  inject,
  Injector,
  untracked,
  viewChild,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Button, Loading, Message } from '@haversack/ui';
import { SessionStore } from '../../core/session/stores/session.store';
import type { DocumentEditor } from '../../features/library/components/document-editor/document-editor';
import { DocumentTitle } from '../../features/library/components/document-title/document-title';
import { NewDocument } from '../../features/library/components/new-document/new-document';
import type { CreatedDocument, LibraryDocument } from '../../features/library/models/document.model';
import { documentAddress } from '../../features/library/rules/document.rules';
import { folderAddress } from '../../features/library/rules/folder.rules';
import { pageParams } from '../../features/library/rules/page.rules';
import { FoldersStore } from '../../features/library/stores/folders.store';
import { NewDocumentStore } from '../../features/library/stores/new-document.store';
import { OpenDocumentStore } from '../../features/library/stores/open-document.store';
import { TitleSearch } from '../../features/search/components/title-search/title-search';
import { SearchStore } from '../../features/search/stores/search.store';
import { Frame } from '../../shared/frame/frame';
import { unavailableMessage } from '../../shared/texts/unavailable-message';
import { DocumentWriting } from './components/document-writing/document-writing';
import { LeaveDialog } from './components/leave-dialog/leave-dialog';

const departureLimit = 30_000;
/** Marks the navigation to a document just created: the text was saved, or given up, before its window opened. */
const toCreatedDocument = Symbol('toCreatedDocument');

@Component({
  imports: [
    Button,
    DocumentTitle,
    DocumentWriting,
    Frame,
    LeaveDialog,
    Loading,
    Message,
    NewDocument,
    RouterLink,
    TitleSearch,
  ],
  providers: [FoldersStore, NewDocumentStore, OpenDocumentStore, SearchStore],
  selector: 'app-document-view',
  styleUrl: './document.css',
  templateUrl: './document.html',
})
export class DocumentView {
  protected readonly store = inject(OpenDocumentStore);
  protected readonly unavailableMessage = unavailableMessage;
  private readonly session = inject(SessionStore);
  protected readonly documentLink = documentAddress;
  protected readonly newDocument = inject(NewDocumentStore);
  private readonly search = inject(SearchStore);
  private readonly folders = inject(FoldersStore);
  private readonly titleSearch = viewChild.required(TitleSearch);
  private readonly router = inject(Router);
  private readonly injector = inject(Injector);
  private readonly params = toSignal(inject(ActivatedRoute).params, { requireSync: true });
  private readonly documentTitle = viewChild.required(DocumentTitle);
  protected readonly writing = viewChild(DocumentWriting);
  private readonly leaveDialog = viewChild.required(LeaveDialog);
  private departureSave: Promise<boolean> | undefined;

  protected readonly spaceId = computed(() => this.params()['spaceId'] as string);
  private readonly documentId = computed(() => this.params()['documentId'] as string);
  private readonly openedId = computed(() => this.store.document()?.id);
  protected readonly searchedSpaceId = computed(() => (this.store.document() === null ? null : this.spaceId()));
  /** Null until the folders are read, which the first search asks for. */
  protected readonly folder = computed(() => {
    const folderId = this.store.document()?.folderId;
    return this.folders.entities().find(({ id }) => id === folderId) ?? null;
  });
  protected readonly folderPage = computed(() =>
    pageParams(Number(this.router.lastSuccessfulNavigation()?.extras.state?.['page'] ?? 1)),
  );

  constructor() {
    effect(() => {
      const spaceId = this.spaceId();
      const documentId = this.documentId();
      untracked(() => void this.store.open(spaceId, documentId));
    });

    // Not with the document: most readings search nothing.
    effect(() => {
      const spaceId = this.spaceId();
      // The count and not the text: a failed search sent again keeps its text, and gives a failed reading another try too.
      const sentCount = this.search.sentCount();

      untracked(() => {
        const status = this.folders.status();
        const hasFailed = status === 'unavailable' || status === 'notReady';

        if (sentCount > 0 && (this.folders.spaceId() !== spaceId || hasFailed)) {
          void this.folders.load(spaceId);
        }
      });
    });

    // Once rendered, so that a screen reader reads the title of the document with the focus it takes.
    afterRenderEffect(() => {
      if (this.openedId() !== undefined) {
        this.focusTitle();
      }
    });

    // A result of the search may still show the title that was replaced.
    let openedBefore: LibraryDocument | null = null;
    effect(() => {
      const opened = this.store.document();
      const isRenamed = opened !== null && opened.id === openedBefore?.id && opened.title !== openedBefore.title;
      openedBefore = opened;

      if (isRenamed) {
        untracked(() => void this.titleSearch().searchAgain());
      }
    });

    // With nothing left to lose, the window has no reason to hold the departure asked for.
    afterRenderEffect(() => {
      const dialog = this.leaveDialog();

      if (dialog.isAsking() && this.writing()?.isAllSaved()) {
        dialog.leave();
      }
    });
  }

  /** What the route asks before this document is left, for another one too. */
  async mayLeave(): Promise<boolean> {
    const dialog = this.leaveDialog();

    if (this.router.currentNavigation()?.extras.info === toCreatedDocument) {
      // A departure that this one cancels may still be asking.
      dialog.stay();
      this.writing()?.giveUp();
      return true;
    }

    // Sent again while the window asks, its choice would go to the departure that this one cancels.
    if (this.isSignedIn() && !dialog.isAsking() && (await this.saveForDeparture())) {
      return true;
    }

    // Signed out, the App goes to the home page: asking would keep the text of the account on screen.
    if (!this.isSignedIn()) {
      return true;
    }

    const isLeaving = await dialog.ask();

    if (isLeaving) {
      this.writing()?.giveUp();
    } else {
      this.focusTitleIfFocusIsLost();
    }

    return isLeaving;
  }

  protected retry(): void {
    // The button leaves the page with its message, and would take the focus with it.
    this.focusTitle();
    void this.store.open(this.spaceId(), this.documentId());
  }

  protected leaveTitle(): void {
    // A browser leaves the field it removes, as the home page replaces this screen: a session ended sends nothing.
    if (this.session.status() !== 'signedOut') {
      this.writing()?.leaveTitle();
    }
  }

  protected takeCursor(editor: DocumentEditor): void {
    // Anywhere else than where the screen left it, the focus is the person's.
    if (this.documentTitle().isHeadingFocused() || document.activeElement === document.body) {
      editor.focus();
    }
  }

  protected focusIfOpen(documentId: string): void {
    // Its address does not change, and the result chosen leaves with the zone: nothing else would move the focus.
    if (documentId === this.documentId()) {
      this.focusTitle();
    }
  }

  /** Settles the text before there is anything to create: « Rester » creates nothing. */
  protected async openCreation(title: string): Promise<void> {
    const isSaved = await this.saveForDeparture();

    // A departure asked before or during the wait takes the place of this creation.
    if (this.router.currentNavigation() !== null || this.session.status() === 'signedOut') {
      return;
    }

    // « Partir » gives nothing up yet: the creation may be cancelled, or fail.
    if (isSaved || (await this.leaveDialog().ask())) {
      this.newDocument.open(title);
    }
  }

  protected showCreated({ documentId, isAwaited }: CreatedDocument): void {
    if (isAwaited) {
      void this.router.navigate(documentAddress(this.spaceId(), documentId), { info: toCreatedDocument });
      return;
    }

    void this.titleSearch().searchAgain();
  }

  protected openFolders(): void {
    const folderId = this.store.document()?.folderId;

    if (folderId !== undefined) {
      void this.router.navigate(folderAddress(this.spaceId(), folderId), { state: { focusFolders: true } });
    }
  }

  /**
   * Resolves to `false` past the limit, and the save goes on. A departure that replaces a waiting one shares its limit:
   * the person has waited since the first, and only the last one may ask.
   */
  private saveForDeparture(): Promise<boolean> {
    const overTheLimit = () => new Promise<boolean>((resolve) => setTimeout(resolve, departureLimit, false));

    this.departureSave ??= Promise.race([this.writing()?.saveNow() ?? Promise.resolve(true), overTheLimit()]).finally(
      () => (this.departureSave = undefined),
    );

    return this.departureSave;
  }

  private isSignedIn(): boolean {
    return this.session.status() === 'signedIn';
  }

  /** A departure asked from the search closes its zone, with what held the focus: the window then gives it to nothing. */
  private focusTitleIfFocusIsLost(): void {
    // After the rendering: until then the window is open, and holds the focus.
    afterNextRender(
      () => {
        if (document.activeElement === document.body) {
          this.focusTitle();
        }
      },
      { injector: this.injector },
    );
  }

  private focusTitle(): void {
    this.documentTitle().focus();
  }
}
