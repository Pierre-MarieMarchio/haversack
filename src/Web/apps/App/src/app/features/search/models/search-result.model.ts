export interface SearchResult {
  readonly id: string;
  readonly title: string;
  /** An instant, in ISO 8601. */
  readonly lastChangedAt: string;
}
