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
  Menu,
  MenuItem,
  MenuTrigger,
  Message,
  Notifications,
  Tooltip,
  type BadgeTone,
  type ButtonVariant,
  type MessageTone,
  type NotificationItem,
} from '@haversack/ui';
import * as icons from '@haversack/ui/icons';

/** Every component of ui in each of its states. Records, not lists: a new variant fails the build until it is shown. */
const buttonVariants: Record<ButtonVariant, string> = { primary: 'Principal', secondary: 'Secondaire', danger: 'Danger', quiet: 'Discret' };
const badgeTones: Record<BadgeTone, string> = { neutral: 'Neutre', accent: 'Accent', danger: 'Danger' };
const messageTones: Record<MessageTone, string> = { info: 'Pas de réseau.', danger: 'Le chargement a échoué.' };

const textStyles = [
  { name: 'Texte', look: '', mark: '' },
  { name: 'Titre 1', look: 'title1', mark: '#' },
  { name: 'Titre 2', look: 'title2', mark: '##' },
];

function entriesOf<Key extends string>(record: Record<Key, string>): [Key, string][] {
  return Object.entries(record) as [Key, string][];
}

@Component({
  imports: [
    Badge,
    Button,
    Card,
    Dialog,
    EmptyState,
    Field,
    FieldControl,
    Icon,
    Loading,
    Menu,
    MenuItem,
    MenuTrigger,
    Message,
    Notifications,
    Tooltip,
  ],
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
  protected readonly italicIcon = icons.italicIcon;
  protected readonly undoIcon = icons.undoIcon;
  protected readonly redoIcon = icons.redoIcon;
  protected readonly indentIcon = icons.indentIcon;
  protected readonly numberedListIcon = icons.numberedListIcon;
  protected readonly chevronDownIcon = icons.chevronDownIcon;

  protected readonly textStyles = textStyles;
  protected readonly textStyle = signal('Titre 1');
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
