export type PageLink = number | 'gap';

export function pageOfAddress(value: string | null): number {
  const page = Number(value);

  return Number.isSafeInteger(page) && page > 0 ? page : 1;
}

export function pageParams(page: number): { readonly page: number | null } {
  return { page: page > 1 ? page : null };
}

export function pageLinks(page: number, totalPages: number): readonly PageLink[] {
  const wanted = [1, page - 1, page, page + 1, totalPages].filter((number) => number >= 1 && number <= totalPages);
  const numbers = [...new Set(wanted)].sort((left, right) => left - right);

  return numbers.flatMap((number, index) => {
    const skipped = number - (numbers[index - 1] ?? 0) - 1;

    if (skipped === 0) {
      return [number];
    }

    return [skipped === 1 ? number - 1 : 'gap', number];
  });
}
