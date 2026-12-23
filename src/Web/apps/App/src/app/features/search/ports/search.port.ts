import { InjectionToken } from '@angular/core';
import type { SearchResult } from '../models/search-result.model';

export type SearchOutcome =
  | { readonly status: 'found'; readonly results: readonly SearchResult[]; readonly totalCount: number }
  | { readonly status: 'nothingToSearch' }
  | { readonly status: 'failed' };

export interface SearchPort {
  searchTitles(spaceId: string, text: string): Promise<SearchOutcome>;
}

export const SEARCH_PORT = new InjectionToken<SearchPort>('SearchPort');
