import { QueryClient, useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import api from '../services/api';
import type {
  DebateResult,
  Group,
  IndividualEvaluation,
  Invitation,
  LeaderboardEntry,
  Team,
  UserStats,
} from './types';

export const queryClient = new QueryClient({
  defaultOptions: { queries: { staleTime: 10_000, retry: 1, refetchOnWindowFocus: false } },
});

/** One place for every cache key, so SignalR events and mutations can invalidate them precisely. */
export const keys = {
  groups: ['groups'] as const,
  myInvitations: ['invitations', 'mine'] as const,
  leaderboard: (groupId: number | null) => ['leaderboard', groupId ?? 'global'] as const,
  userStats: (userId: string | undefined, groupId: number | null) =>
    ['userStats', userId, groupId ?? 'global'] as const,
  debateResult: (debateId: number) => ['debate', debateId, 'result'] as const,
  debateTeams: (debateId: number) => ['debate', debateId, 'teams'] as const,
  individualEvaluation: (debateId: number, userId: string) =>
    ['debate', debateId, 'evaluation', userId] as const,
};

/** The server's message for a failed request (ProblemDetails `message`), or a fallback. */
export const errorMessage = (error: unknown, fallback: string): string => {
  const data = (error as { response?: { data?: { message?: string } } })?.response?.data;
  return data?.message || fallback;
};

export const useGroups = () =>
  useQuery({
    queryKey: keys.groups,
    queryFn: async () => (await api.get<Group[]>('/Group')).data ?? [],
  });

export const useMyInvitations = () =>
  useQuery({
    queryKey: keys.myInvitations,
    queryFn: async () => (await api.get<Invitation[]>('/Invitation/mine')).data ?? [],
  });

export const useLeaderboard = (groupId: number | null) =>
  useQuery({
    queryKey: keys.leaderboard(groupId),
    queryFn: async () => {
      const url = groupId ? `/Leaderboard/group/${groupId}` : '/Leaderboard/global';
      return (await api.get<LeaderboardEntry[]>(url, { params: { top: 100 } })).data ?? [];
    },
  });

export const useUserStats = (userId: string | undefined, groupId: number | null) =>
  useQuery({
    queryKey: keys.userStats(userId, groupId),
    enabled: !!userId,
    retry: false, // a player without stats gets a 404; that is not worth retrying
    queryFn: async () =>
      (
        await api.get<UserStats>(`/Leaderboard/user/${userId}/stats`, {
          params: groupId ? { groupId } : undefined,
        })
      ).data,
  });

export const useDebateResult = (debateId: number) =>
  useQuery({
    queryKey: keys.debateResult(debateId),
    queryFn: async () => (await api.get<DebateResult>(`/Debate/${debateId}/result`)).data,
  });

/** Every team member's evaluation for a debate; members without one are skipped. */
export const useDebateEvaluations = (debateId: number) =>
  useQuery({
    queryKey: ['debate', debateId, 'evaluations'] as const,
    queryFn: async () => {
      const teams = (await api.get<Team[]>(`/Team/debate/${debateId}`)).data ?? [];
      const members = teams.flatMap((t) => t.members ?? []);
      const settled = await Promise.allSettled(
        members.map(async (m) =>
          (await api.get<IndividualEvaluation>(`/AI/individual/${debateId}/${m.userId}`)).data
        )
      );
      return settled.flatMap((r) => (r.status === 'fulfilled' ? [r.value] : []));
    },
  });

export const useCreateGroup = () => {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: async (name: string) => (await api.post<Group>('/Group', { name })).data,
    onSuccess: () => qc.invalidateQueries({ queryKey: keys.groups }),
  });
};

export const useLeaveGroup = () => {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: async (groupId: number) => (await api.post(`/Group/${groupId}/leave`)).data,
    onSuccess: () => qc.invalidateQueries({ queryKey: keys.groups }),
  });
};

export const useAcceptInvitation = () => {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: async (code: string) =>
      (await api.post(`/Invitation/${encodeURIComponent(code)}/accept`)).data,
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: keys.groups });
      qc.invalidateQueries({ queryKey: keys.myInvitations });
    },
  });
};
