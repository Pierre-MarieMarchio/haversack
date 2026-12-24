export type TitleProblem = 'missing' | 'tooLong' | 'changedElsewhere';

export const titleMessages: Readonly<Record<TitleProblem, string>> = {
  missing: $localize`Donnez un titre à votre document pour continuer.`,
  tooLong: $localize`500 caractères au plus.`,
  changedElsewhere: $localize`Ce titre a changé ailleurs. Le vôtre n'est pas enregistré : copiez-le, puis rechargez la page.`,
};

export function titleProblemOf(title: string): Exclude<TitleProblem, 'changedElsewhere'> | null {
  const { length } = title.trim();

  if (length === 0) {
    return 'missing';
  }

  return length > 500 ? 'tooLong' : null;
}

/** As the server keeps a title: without its outer spaces. */
export function isSameTitle(one: string, other: string): boolean {
  return one.trim() === other.trim();
}
