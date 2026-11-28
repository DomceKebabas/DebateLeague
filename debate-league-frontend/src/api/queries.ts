import { QueryClient, useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import api from '../services/api';
import type {
    Argument,
    Debate,
    DebateResult,
    Group,
    IndividualEvaluation,
    Invitation,
    LeaderboardEntry,
    Message,
    Team,
    Turn,
    UserStats,
    Vote,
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
                members.map(
                    async (m) =>
                        (
                            await api.get<IndividualEvaluation>(
                                `/AI/individual/${debateId}/${m.userId}`,
                            )
                        ).data,
                ),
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

// ---------------------------------------------------------------------------------------------
// Debate room
// ---------------------------------------------------------------------------------------------

const isNotFound = (error: unknown) =>
    (error as { response?: { status?: number } })?.response?.status === 404;

/** The body of a GET, or null when the server answers 404 ("no current turn", "no team"). */
async function getOrNull<T>(url: string): Promise<T | null> {
    try {
        return (await api.get<T>(url)).data ?? null;
    } catch (error) {
        if (isNotFound(error)) return null;
        throw error;
    }
}

export const roomKeys = {
    activeDebate: (groupId: number) => ['activeDebate', groupId] as const,
    teams: (debateId: number) => ['debate', debateId, 'teams'] as const,
    turns: (debateId: number) => ['debate', debateId, 'turns'] as const,
    currentTurn: (debateId: number) => ['debate', debateId, 'currentTurn'] as const,
    isMyTurn: (debateId: number) => ['debate', debateId, 'isMyTurn'] as const,
    arguments: (debateId: number) => ['debate', debateId, 'arguments'] as const,
    votes: (debateId: number) => ['debate', debateId, 'votes'] as const,
    messages: (groupId: number, debateId: number | null) =>
        ['messages', groupId, debateId ?? 'group'] as const,
};

const POLL_WHILE_EVALUATING_MS = 3000;

/** The group's current debate (the first active one), or null. Polls while it is being scored. */
export const useActiveDebate = (groupId: number) =>
    useQuery({
        queryKey: roomKeys.activeDebate(groupId),
        queryFn: async () =>
            (await api.get<Debate[]>('/Debate/active', { params: { groupId } })).data?.[0] ?? null,
        refetchInterval: (query) => {
            const status = query.state.data?.status;
            return status === 'AwaitingEvaluation' || status === 'Evaluating'
                ? POLL_WHILE_EVALUATING_MS
                : false;
        },
    });

/** Everything the room shows about one debate. */
export const useDebateRoom = (debateId: number | undefined) => {
    const enabled = debateId !== undefined;
    const id = debateId ?? 0;

    const teams = useQuery({
        queryKey: roomKeys.teams(id),
        enabled,
        queryFn: async () => (await api.get<Team[]>(`/Team/debate/${id}`)).data ?? [],
    });
    const turns = useQuery({
        queryKey: roomKeys.turns(id),
        enabled,
        queryFn: async () => (await api.get<Turn[]>(`/Turn/debate/${id}/history`)).data ?? [],
    });
    const currentTurn = useQuery({
        queryKey: roomKeys.currentTurn(id),
        enabled,
        queryFn: () => getOrNull<Turn>(`/Turn/debate/${id}/current`),
    });
    const isMyTurn = useQuery({
        queryKey: roomKeys.isMyTurn(id),
        enabled: enabled && !!currentTurn.data,
        queryFn: async () =>
            (await api.get<{ isYourTurn?: boolean }>(`/Turn/debate/${id}/is-my-turn`)).data,
    });
    const debateArguments = useQuery({
        queryKey: roomKeys.arguments(id),
        enabled,
        queryFn: async () => (await api.get<Argument[]>(`/Debate/${id}/arguments`)).data ?? [],
    });
    const votes = useQuery({
        queryKey: roomKeys.votes(id),
        enabled,
        queryFn: async () => (await api.get<Vote[]>(`/Debate/${id}/votes`)).data ?? [],
    });

    return {
        teams: teams.data ?? [],
        turns: turns.data ?? [],
        currentTurn: currentTurn.data ?? null,
        isMyTurn: !!currentTurn.data && !!isMyTurn.data?.isYourTurn,
        arguments: debateArguments.data ?? [],
        votes: votes.data ?? [],
        isLoading:
            enabled &&
            (teams.isLoading ||
                turns.isLoading ||
                currentTurn.isLoading ||
                debateArguments.isLoading ||
                votes.isLoading),
    };
};

/** After any change to a debate, reload what the room shows (the debate and its group's current debate). */
function useRefreshDebate(groupId: number) {
    const qc = useQueryClient();
    return (debateId: number) =>
        Promise.all([
            qc.invalidateQueries({ queryKey: ['debate', debateId] }),
            qc.invalidateQueries({ queryKey: roomKeys.activeDebate(groupId) }),
        ]);
}

export const useVote = (groupId: number, debateId: number) => {
    const refresh = useRefreshDebate(groupId);
    return useMutation({
        mutationFn: async (isPro: boolean) =>
            (await api.post(`/Debate/${debateId}/vote`, { isPro })).data,
        onSuccess: () => refresh(debateId),
    });
};

export const useCreateTeams = (groupId: number, debateId: number) => {
    const refresh = useRefreshDebate(groupId);
    return useMutation({
        mutationFn: async () => (await api.post(`/Team/debate/${debateId}/create-teams`)).data,
        onSuccess: () => refresh(debateId),
    });
};

export const useInitializeTurns = (groupId: number, debateId: number) => {
    const refresh = useRefreshDebate(groupId);
    return useMutation({
        mutationFn: async () => (await api.post(`/Turn/debate/${debateId}/initialize`)).data,
        onSuccess: () => refresh(debateId),
    });
};

/** The server sets the author and the side; only the text is sent. */
export const useSubmitArgument = (groupId: number, debateId: number) => {
    const refresh = useRefreshDebate(groupId);
    return useMutation({
        mutationFn: async (content: string) =>
            (await api.post<Argument>('/Argument', { debateRoundId: debateId, content })).data,
        onSuccess: () => refresh(debateId),
    });
};

export const useCreateDebate = (groupId: number) => {
    const qc = useQueryClient();
    return useMutation({
        mutationFn: async (topic: string) => {
            const start = new Date();
            const end = new Date(start);
            end.setDate(end.getDate() + 7);
            return (
                await api.post<Debate>('/Debate', {
                    topic,
                    groupId,
                    startDate: start.toISOString(),
                    endDate: end.toISOString(),
                })
            ).data;
        },
        onSuccess: () => qc.invalidateQueries({ queryKey: roomKeys.activeDebate(groupId) }),
    });
};

// Chat

export const useMessages = (groupId: number, debateId: number | null) =>
    useQuery({
        queryKey: roomKeys.messages(groupId, debateId),
        queryFn: async () => {
            const url = debateId ? `/Message/debate/${debateId}` : `/Message/group/${groupId}`;
            return (await api.get<Message[]>(url)).data ?? [];
        },
    });

export const useSendMessage = (groupId: number, debateId: number | null) =>
    useMutation({
        // The sender sees the message through the ReceiveMessage push, like everyone else.
        mutationFn: async (content: string) =>
            (await api.post<Message>('/Message', { content, groupId, debateRoundId: debateId }))
                .data,
    });
