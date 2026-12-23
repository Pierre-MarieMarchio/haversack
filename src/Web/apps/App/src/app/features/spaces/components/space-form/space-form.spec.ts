import { inputBinding } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { stubScrollIntoView } from '../../../../../testing/scroll-into-view';
import type { SpaceDraft } from '../../models/space.model';
import { SpaceForm } from './space-form';

type Control = HTMLInputElement | HTMLTextAreaElement | HTMLSelectElement;

const nameLabel = 'Nom de la campagne';
const descriptionLabel = 'Description (facultatif)';
const gameSystemLabel = 'Système de jeu (facultatif)';
const nameMissing = 'Donnez un nom à votre campagne pour continuer.';

function present<T>(value: T | null | undefined, what: string): T {
  if (value === null || value === undefined) {
    throw new Error(`No ${what}`);
  }
  return value;
}

async function open(save: (draft: SpaceDraft) => Promise<void> = () => Promise.resolve()) {
  const scrollIntoView = stubScrollIntoView();
  const saved = vi.fn(save);
  const fixture = TestBed.createComponent(SpaceForm, { bindings: [inputBinding('save', () => saved)] });
  await fixture.whenStable();
  const page = fixture.nativeElement as HTMLElement;

  const field = (label: string) => {
    const found = present(
      [...page.querySelectorAll('ui-field')].find((candidate) => candidate.querySelector('label')?.textContent === label),
      `field labelled ${label}`,
    );
    return {
      control: present(found.querySelector<Control>('[uiControl]'), 'control'),
      error: () => found.querySelector('.error')?.textContent,
    };
  };

  const submitButton = () => present(page.querySelector<HTMLButtonElement>('button[type="submit"]'), 'submit button');

  return {
    saved,
    scrollIntoView,
    close: () => {
      fixture.destroy();
    },
    page,
    field,
    submitButton,
    name: field(nameLabel),
    description: field(descriptionLabel),
    gameSystem: field(gameSystemLabel),
    type: field('Type'),
    enter: async (control: Control, text: string) => {
      control.value = text;
      control.dispatchEvent(new Event('input'));
      await fixture.whenStable();
    },
    leaveFor: async (control: Control, next: Control) => {
      control.focus();
      next.focus();
      await fixture.whenStable();
    },
    // jsdom moves no focus on a click, and the name, focused on opening, would pass the focus assertions by itself.
    submit: async () => {
      submitButton().focus();
      submitButton().click();
      await fixture.whenStable();
    },
  };
}

describe('SpaceForm', () => {
  it('asks for a name, a description, a game system and a type, with no example in the fields', async () => {
    const { page, submitButton, type } = await open();

    expect([...page.querySelectorAll('label')].map((label) => label.textContent)).toEqual([
      nameLabel,
      descriptionLabel,
      gameSystemLabel,
      'Type',
    ]);
    expect([...type.control.querySelectorAll('option')].map((option) => option.textContent)).toEqual([
      'Campagne',
      'One-shot',
    ]);
    expect(submitButton().textContent).toBe('Créer la campagne');
    expect(page.querySelector('[placeholder]')).toBeNull();
  });

  it('has the cursor in the name field on opening', async () => {
    const { name } = await open();

    expect(document.activeElement).toBe(name.control);
  });

  it('marks the name, and only the name, as required', async () => {
    const { name, description, gameSystem } = await open();

    expect([name, description, gameSystem].map(({ control }) => control.hasAttribute('required'))).toEqual([
      true,
      false,
      false,
    ]);
  });

  it('lets the browser cut no text short', async () => {
    const { page } = await open();

    expect(page.querySelector('[maxlength]')).toBeNull();
  });

  it.each([
    ['no name', ''],
    ['a name of spaces', '   '],
  ])('refuses %s, says so under the field and puts the focus there', async (_case, text) => {
    const { saved, name, enter, submit } = await open();
    await enter(name.control, text);

    await submit();

    expect(saved).not.toHaveBeenCalled();
    expect(name.error()).toBe(nameMissing);
    expect(document.activeElement).toBe(name.control);
  });

  it.each<[string, number, string]>([
    [nameLabel, 101, '100 caractères au plus.'],
    [descriptionLabel, 1001, '1 000 caractères au plus.'],
    [gameSystemLabel, 101, '100 caractères au plus.'],
  ])('refuses %s of %i characters, and puts the focus on it', async (label, length, message) => {
    const { saved, name, field, enter, submit } = await open();
    await enter(name.control, 'Les Brumes');
    await enter(field(label).control, 'a'.repeat(length));

    await submit();

    expect(saved).not.toHaveBeenCalled();
    expect(field(label).error()).toBe(message);
    expect(document.activeElement).toBe(field(label).control);
  });

  it('puts the focus on the first of two refused fields', async () => {
    const { name, description, gameSystem, enter, submit } = await open();
    await enter(name.control, 'Les Brumes');
    await enter(description.control, 'a'.repeat(1001));
    await enter(gameSystem.control, 'a'.repeat(101));

    await submit();

    expect(document.activeElement).toBe(description.control);
  });

  it.each<[string, string, string, string]>([
    [nameLabel, '', nameMissing, descriptionLabel],
    [nameLabel, 'a'.repeat(101), '100 caractères au plus.', descriptionLabel],
    [descriptionLabel, 'a'.repeat(1001), '1 000 caractères au plus.', gameSystemLabel],
    [gameSystemLabel, 'a'.repeat(101), '100 caractères au plus.', 'Type'],
  ])('says what is wrong with %s once left, without moving the focus', async (label, text, message, next) => {
    const { field, enter, leaveFor } = await open();
    await enter(field(label).control, text);
    expect(field(label).error()).toBe('');

    await leaveFor(field(label).control, field(next).control);

    expect(field(label).error()).toBe(message);
    expect(document.activeElement).toBe(field(next).control);
  });

  it('takes texts at their limit whatever the spaces around them', async () => {
    const { saved, name, description, gameSystem, enter, submit } = await open();
    await enter(name.control, `  ${'n'.repeat(100)}  `);
    await enter(description.control, `  ${'d'.repeat(1000)}  `);
    await enter(gameSystem.control, `  ${'s'.repeat(100)}  `);

    await submit();

    expect(saved).toHaveBeenCalledExactlyOnceWith({
      name: 'n'.repeat(100),
      description: 'd'.repeat(1000),
      gameSystem: 's'.repeat(100),
      type: 'CAMPAIGN',
    });
  });

  it('saves a campaign with a name alone, an empty optional text being none', async () => {
    const { saved, name, description, enter, submit } = await open();
    await enter(name.control, '  Les Brumes  ');
    await enter(description.control, '   ');

    await submit();

    expect(saved).toHaveBeenCalledExactlyOnceWith({
      name: 'Les Brumes',
      description: null,
      gameSystem: null,
      type: 'CAMPAIGN',
    });
  });

  it('saves a one-shot once chosen, with its trimmed texts', async () => {
    const { saved, name, description, gameSystem, type, enter, submit } = await open();
    await enter(name.control, 'La Nuit');
    await enter(description.control, '  Une enquête.  ');
    await enter(gameSystem.control, '  Brindlewood ');
    await enter(type.control, 'ONE_SHOT');

    await submit();

    expect(saved).toHaveBeenCalledExactlyOnceWith({
      name: 'La Nuit',
      description: 'Une enquête.',
      gameSystem: 'Brindlewood',
      type: 'ONE_SHOT',
    });
  });

  it('brings the block of its button into view once a send leaves it open, not before', async () => {
    let answer: () => void = () => undefined;
    const { scrollIntoView, submitButton, name, enter, submit } = await open(
      () => new Promise((resolve) => (answer = resolve)),
    );
    await enter(name.control, 'Les Brumes');
    await submit();
    expect(scrollIntoView).not.toHaveBeenCalled();

    answer();

    await vi.waitFor(() => {
      expect(scrollIntoView).toHaveBeenCalledExactlyOnceWith({ block: 'nearest' });
    });
    expect(scrollIntoView.mock.contexts[0]).toBe(submitButton().parentElement);
    expect(submitButton().parentElement?.querySelector('ui-field')).toBeNull();
  });

  it('scrolls nothing, and throws nothing, when it is gone before the send ends', async () => {
    let answer: () => void = () => undefined;
    const { scrollIntoView, close, name, enter, submit } = await open(
      () => new Promise((resolve) => (answer = resolve)),
    );
    await enter(name.control, 'Les Brumes');
    await submit();

    close();
    answer();
    await new Promise((resolve) => setTimeout(resolve));

    expect(scrollIntoView).not.toHaveBeenCalled();
  });

  it('ignores a second send while the first is still being saved', async () => {
    const { saved, name, enter, submit } = await open(() => new Promise(() => undefined));
    await enter(name.control, 'Les Brumes');

    await submit();
    await submit();

    expect(saved).toHaveBeenCalledOnce();
  });
});
