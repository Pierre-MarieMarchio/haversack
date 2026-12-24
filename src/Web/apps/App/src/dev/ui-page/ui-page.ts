import { Component, DOCUMENT, inject, signal } from '@angular/core';
import {
  Badge,
  Button,
  Card,
  Dialog,
  EmptyState,
  Field,
  FieldControl,
  Icon,
  Loading,
  Message,
  Notifications,
  type BadgeTone,
  type ButtonVariant,
  type MessageTone,
  type NotificationItem,
} from '@haversack/ui';
import * as icons from '@haversack/ui/icons';

/** Every component of ui in each of its states. Records, not lists: a new variant fails the build until it is shown. */
const buttonVariants: Record<ButtonVariant, string> = { primary: 'Principal', secondary: 'Secondaire', danger: 'Danger' };
const badgeTones: Record<BadgeTone, string> = { neutral: 'Neutre', accent: 'Accent', danger: 'Danger' };
const messageTones: Record<MessageTone, string> = { info: 'Pas de réseau.', danger: 'Le chargement a échoué.' };

function entriesOf<Key extends string>(record: Record<Key, string>): [Key, string][] {
  return Object.entries(record) as [Key, string][];
}

@Component({
  imports: [Badge, Button, Card, Dialog, EmptyState, Field, FieldControl, Icon, Loading, Message, Notifications],
  selector: 'app-ui-page',
  styleUrl: './ui-page.css',
  templateUrl: './ui-page.html',
})
export class UiPage {
  private readonly root = inject(DOCUMENT).documentElement;

  protected readonly buttonVariants = entriesOf(buttonVariants);
  protected readonly badgeTones = entriesOf(badgeTones);
  protected readonly messageTones = entriesOf(messageTones);
  protected readonly icons = Object.entries(icons);
  protected readonly boldIcon = icons.boldIcon;

  protected readonly isDark = signal(false);
  protected readonly isDialogOpen = signal(false);
  protected readonly hasDeletionFailed = signal(false);
  protected readonly notifications = signal<readonly NotificationItem[]>([]);

  protected switchTheme(): void {
    this.isDark.update((isDark) => !isDark);
    if (this.isDark()) this.root.dataset['theme'] = 'dark';
    else delete this.root.dataset['theme'];
  }

  protected openDialog(): void {
    this.hasDeletionFailed.set(false);
    this.isDialogOpen.set(true);
  }

  protected notify(): void {
    this.notifications.update((shown) => [...shown, { id: crypto.randomUUID(), text: 'Campagne créée.' }]);
  }

  protected dismiss(id: string): void {
    this.notifications.update((shown) => shown.filter((notification) => notification.id !== id));
  }
}
