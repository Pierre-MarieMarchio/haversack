export type SpaceType = 'CAMPAIGN' | 'ONE_SHOT';

export interface SpaceDraft {
  readonly name: string;
  readonly description: string | null;
  readonly gameSystem: string | null;
  readonly type: SpaceType;
}

export interface Space {
  readonly id: string;
  readonly name: string;
}

export interface SpaceLimit {
  readonly active: number;
  readonly limit: number;
}

export interface SpaceSummary {
  readonly id: string;
  readonly name: string;
  readonly type: SpaceType;
}
