import type { Argument, Debate, Team, Vote } from '../api/types';

export const findMyTeam = (teams: Team[], userId: string | null | undefined) =>
  userId ? teams.find((t) => t.members?.some((m) => m.userId === userId)) : undefined;

export const findMyMember = (team: Team | undefined, userId: string | null | undefined) =>
  team?.members?.find((m) => m.userId === userId);

export const findMyVote = (votes: Vote[], userId: string | null | undefined) =>
  userId ? votes.find((v) => v.userId === userId) : undefined;

/** True once every team member has submitted their one argument. */
export const allMembersSubmitted = (teams: Team[], debateArguments: Argument[]) => {
  const totalMembers = teams.reduce((sum, t) => sum + (t.members?.length ?? 0), 0);
  if (totalMembers === 0) return false;
  return new Set(debateArguments.map((a) => a.userId)).size >= totalMembers;
};

/** AwaitingEvaluation and Evaluating are shown to players as one state. */
export const isBeingEvaluated = (debate: Pick<Debate, 'status'>) =>
  debate.status === 'AwaitingEvaluation' || debate.status === 'Evaluating';

/**
 * Whether the room should show "AI is evaluating": the server is scoring it, or the last argument
 * just came in and the status has not caught up yet. Finished debates never wait.
 */
export const isWaitingForEvaluation = (
  debate: Pick<Debate, 'status'>,
  everyoneSubmitted: boolean,
  hasCurrentTurn: boolean
) =>
  isBeingEvaluated(debate) ||
  (debate.status === 'Active' && everyoneSubmitted && !hasCurrentTurn);
