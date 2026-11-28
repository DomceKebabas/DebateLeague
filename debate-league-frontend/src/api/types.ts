import type { components } from './schema';

// Generated from the backend's OpenAPI document (`npm run gen:api`); never edit schema.d.ts by hand.
type Schemas = components['schemas'];

export type User = Schemas['UserReadDto'];
export type Group = Schemas['GroupReadDto'];
export type Invitation = Schemas['InvitationReadDto'];
export type Debate = Schemas['DebateRoundReadDto'];
export type Team = Schemas['TeamReadDto'];
export type Turn = Schemas['TurnReadDto'];
export type Argument = Schemas['ArgumentReadDto'];
export type DebateResult = Schemas['AIResultReadDto'];
export type IndividualEvaluation = Schemas['IndividualEvaluationReadDto'];
export type LeaderboardEntry = Schemas['LeaderboardEntryDto'];
export type UserStats = Schemas['UserStatsDto'];
export type Message = Schemas['MessageReadDto'];
export type Vote = Schemas['VoteReadDto'];
