import { afterRenderEffect, Component, computed, effect, ElementRef, inject, untracked, viewChild } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Button, Loading, Message } from '@haversack/ui';
import { SessionStore } from '../../core/session/stores/session.store';
import type { DocumentEditor } from '../../features/library/components/document-editor/document-editor';
import { pageParams } from '../../features/library/rules/page.rules';
import { OpenDocumentStore } from '../../features/library/stores/open-document.store';
import { Frame } from '../../shared/frame/frame';
import { unavailableMessage } from '../../shared/texts/unavailable-message';
import { DocumentWriting } from './components/document-writing/document-writing';
import { LeaveDialog } from './components/leave-dialog/leave-dialog';

const titleBeforeReading = $localize`Haversack`;
const departureLimit = 30_000;

@Component({
  imports: [Button, DocumentWriting, Frame, LeaveDialog, Loading, Message, RouterLink],
  providers: [OpenDocumentStore],
  selector: 'app-document-view',
  styleUrl: './document.css',
  templateUrl: './document.html',
})
export class DocumentView {
  protected readonly store = inject(OpenDocumentStore);
  protected readonly unavailableMessage = unavailableMessage;
  private readonly session = inject(SessionStore);
  private readonly router = inject(Router);
  private readonly params = toSignal(inject(ActivatedRoute).params, { requireSync: true });
  private readonly title = viewChild.required<ElementRef<HTMLElement>>('title');
  private readonly writing = viewChild(DocumentWriting);
  private readonly leaveDialog = viewChild.required(LeaveDialog);
  private departureSave: Promise<boolean> | undefined;

  protected readonly spaceId = computed(() => this.params()['spaceId'] as string);
  private readonly documentId = computed(() => this.params()['documentId'] as string);
  private readonly openedId = computed(() => this.store.document()?.id);
  protected readonly heading = computed(() => this.store.document()?.title ?? titleBeforeReading);
  protected readonly folderPage = computed(() =>
    pageParams(Number(this.router.lastSuccessfulNavigation()?.extras.state?.['page'] ?? 1)),
  );

  constructor() {
    effect(() => {
      const spaceId = this.spaceId();
      const documentId = this.documentId();
      untracked(() => void this.store.open(spaceId, documentId));
    });

    // Once rendered, so that a screen reader reads the title of the document with the focus it takes.
    afterRenderEffect(() => {
      if (this.openedId() !== undefined) {
        this.focusTitle();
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
    }

    return isLeaving;
  }

  protected retry(): void {
    // The button leaves the page with its message, and would take the focus with it.
    this.focusTitle();
    void this.store.open(this.spaceId(), this.documentId());
  }

  protected takeCursor(editor: DocumentEditor): void {
    const focused = document.activeElement;

    // Anywhere else than where the screen left it, the focus is the person's.
    if (focused === this.title().nativeElement || focused === document.body) {
      editor.focus();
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

  private focusTitle(): void {
    this.title().nativeElement.focus();
  }
}
