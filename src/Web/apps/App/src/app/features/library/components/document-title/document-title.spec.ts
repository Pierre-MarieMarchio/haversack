import { inputBinding, outputBinding, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { found } from '../../../../../testing/written-page';
import { titleMessages, type TitleProblem } from '../../rules/title.rules';
import { DocumentTitle } from './document-title';

interface Shown {
  readonly hasField?: boolean;
  readonly savedTitle?: string | null;
}

async function show({ hasField = true, savedTitle = 'Aria' }: Shown = {}) {
  const inputs = {
    savedTitle: signal(savedTitle),
    fieldTitle: signal(savedTitle ?? ''),
    problem: signal<TitleProblem | null>(null),
    hasField: signal(hasField),
  };
  const written = vi.fn<(title: string) => void>();
  const left = vi.fn<() => void>();
  const textAsked = vi.fn<() => void>();
  const fixture = TestBed.createComponent(DocumentTitle, {
    bindings: [
      inputBinding('savedTitle', inputs.savedTitle),
      inputBinding('fieldTitle', inputs.fieldTitle),
      inputBinding('problem', inputs.problem),
      inputBinding('hasField', inputs.hasField),
      outputBinding('written', written),
      outputBinding('left', left),
      outputBinding('textAsked', textAsked),
    ],
  });
  const element = fixture.nativeElement as HTMLElement;
  document.body.append(element);
  await fixture.whenStable();

  const heading = () => found(element.querySelector('h1'), 'title');
  const field = () => found(element.querySelector('textarea'), 'field');

  return {
    ...inputs,
    component: fixture.componentInstance,
    element,
    heading,
    field,
    written,
    left,
    textAsked,
    settle: () => fixture.whenStable(),
    press: (init: KeyboardEventInit) => {
      const event = new KeyboardEvent('keydown', { ...init, bubbles: true, cancelable: true });
      field().dispatchEvent(event);
      return event;
    },
    /** jsdom neither pastes nor drops: this leaves the field as a browser would. */
    insert: async (value: string, cursor: number, inputType: string) => {
      field().value = value;
      field().setSelectionRange(cursor, cursor);
      field().dispatchEvent(new InputEvent('input', { inputType, bubbles: true }));
      await fixture.whenStable();
    },
    error: () => element.querySelector('[aria-live="polite"]')?.textContent,
  };
}

describe('DocumentTitle', () => {
  it('shows a title of its own, out of sight, until the saved one is read', async () => {
    const { heading, element } = await show({ hasField: false, savedTitle: null });

    expect(heading().textContent).toBe('Haversack');
    expect(heading().classList).toContain('hidden-from-sight');
    expect(element.querySelector('textarea')).toBeNull();
  });

  it('is a plain title without the field, named by its text, which no label comes before', async () => {
    const { heading, element } = await show({ hasField: false });

    expect(heading().textContent).toBe('Aria');
    expect(heading().classList).not.toContain('hidden-from-sight');
    expect(heading().getAttribute('tabindex')).toBe('-1');
    expect(heading().hasAttribute('aria-label')).toBe(false);
    expect(element.querySelector('textarea')).toBeNull();
    expect(element.querySelector('label')?.textContent).toBe('');
  });

  it('puts in the title a field named « Titre », the title keeping the saved name', async () => {
    const { heading, field, fieldTitle, settle } = await show();

    fieldTitle.set('');
    await settle();

    expect(field().labels[0].textContent).toBe('Titre');
    expect(field().labels[0].classList).toContain('hidden-from-sight');
    expect(field().closest('h1')).toBe(heading());
    expect(heading().getAttribute('aria-label')).toBe('Aria');
    expect(field().rows).toBe(1);
  });

  it('shows in the field what it is given, and grows it by a copy of the same text', async () => {
    const { heading, field, fieldTitle, settle } = await show();

    fieldTitle.set('Aria la Grise ');
    await settle();

    expect(field().value).toBe('Aria la Grise ');
    expect(heading().querySelector('[aria-hidden="true"]')?.textContent).toBe('Aria la Grise ');
    expect(heading().textContent).toBe('Aria la Grise ');
  });

  it('keeps the same title element, with its focus, when the field arrives', async () => {
    const { component, heading, hasField, settle } = await show({ hasField: false });
    const before = heading();
    component.focus();
    expect(component.isHeadingFocused()).toBe(true);

    hasField.set(true);
    await settle();

    expect(heading()).toBe(before);
    expect(document.activeElement).toBe(before);
  });

  it('says what is written, and when the field is left', async () => {
    const { field, written, left, insert } = await show();

    await insert('Aria!', 5, 'insertText');
    expect(written).toHaveBeenCalledExactlyOnceWith('Aria!');
    expect(left).not.toHaveBeenCalled();

    field().focus();
    field().blur();

    expect(left).toHaveBeenCalledOnce();
  });

  it.each([
    ['Enter', {}],
    ['Shift+Enter', { shiftKey: true }],
  ])('asks for the text on %s, without a line break', async (_name, modifiers) => {
    const { press, textAsked, written } = await show();

    const event = press({ key: 'Enter', ...modifiers });

    expect(event.defaultPrevented).toBe(true);
    expect(textAsked).toHaveBeenCalledOnce();
    expect(written).not.toHaveBeenCalled();
  });

  it('leaves Enter to the composition of an accent or an ideogram', async () => {
    const { press, textAsked } = await show();

    const event = press({ key: 'Enter', isComposing: true });

    expect(event.defaultPrevented).toBe(false);
    expect(textAsked).not.toHaveBeenCalled();
  });

  it.each(['insertFromPaste', 'insertFromDrop'])(
    'turns each line break of %s into a space, the cursor kept',
    async (inputType) => {
      const { field, written, insert } = await show();

      await insert('Ar\nde la\n\nbrumeia', 8, inputType);

      expect(field().value).toBe('Ar de la  brumeia');
      expect([field().selectionStart, field().selectionEnd]).toEqual([8, 8]);
      expect(written).toHaveBeenCalledExactlyOnceWith('Ar de la  brumeia');
    },
  );

  it.each(['missing', 'tooLong', 'changedElsewhere'] as const)('says %s under the field', async (said) => {
    const { field, error, problem, settle } = await show();
    expect(error()).toBe('');

    problem.set(said);
    await settle();

    expect(error()).toBe(titleMessages[said]);
    expect(field().getAttribute('aria-invalid')).toBe('true');
    const description = field().getAttribute('aria-describedby') ?? '';
    expect(document.getElementById(description)?.textContent).toBe(titleMessages[said]);
  });
});
