export function limitReachedMessage(limit: number): string {
  return $localize`La limite de ${limit}:limit: campagnes ou one-shots actifs est atteinte. Vous ne pouvez pas en créer d'autre pour l'instant.`;
}
