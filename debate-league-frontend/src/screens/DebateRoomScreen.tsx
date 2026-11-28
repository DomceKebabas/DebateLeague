import { useState } from 'react';
import { useQueryClient } from '@tanstack/react-query';
import { useAuth } from '../contexts/AuthContext';
import { useSignalR } from '../contexts/SignalRContext';
import {
  errorMessage,
  roomKeys,
  useActiveDebate,
  useDebateRoom,
  useGroups,
  useInitializeTurns,
  useSubmitArgument,
} from '../api/queries';
import { useTimeoutFlag } from '../hooks/useTimeoutFlag';
import {
  allMembersSubmitted,
  findMyMember,
  findMyTeam,
  findMyVote,
  isWaitingForEvaluation,
} from '../utils/debateState';
import { useToast } from '../components/Toast';
import TeamDisplay from '../components/debates/TeamDisplay';
import TurnIndicator from '../components/debates/TurnIndicator';
import ArgumentForm from '../components/debates/ArgumentForm';
import ArgumentList from '../components/debates/ArgumentList';
import ChatPanel from '../components/chat/ChatPanel';
import RoomHeader from '../components/room/RoomHeader';
import NoActiveDebate from '../components/room/NoActiveDebate';
import DebateSummary from '../components/room/DebateSummary';
import VotingPanel from '../components/room/VotingPanel';
import EvaluationBanner from '../components/room/EvaluationBanner';
import ResultsView from '../components/room/ResultsView';

const EVALUATION_TIMEOUT_MS = 45_000;

interface Props {
  groupId: number;
  onBack: () => void;
  onViewLeaderboard: () => void;
}

export default function DebateRoomScreen({ groupId, onBack, onViewLeaderboard }: Props) {
  const { user } = useAuth();
  const { status: connectionStatus } = useSignalR();
  const queryClient = useQueryClient();

  const { data: groups } = useGroups();
  const isOwner = !!groups?.find((g) => g.id === groupId)?.isOwner;

  const activeDebate = useActiveDebate(groupId);
  const debate = activeDebate.data ?? undefined;
  const debateId = debate?.id;
  const room = useDebateRoom(debateId);

  const initializeTurns = useInitializeTurns(groupId, debateId ?? 0);
  const submitArgument = useSubmitArgument(groupId, debateId ?? 0);
  const toast = useToast();

  // An evaluated debate opens on its results; "View Debate Details" switches to the room for that debate.
  const [detailsOpenFor, setDetailsOpenFor] = useState<number | null>(null);
  const showResults = debate?.status === 'Evaluated' && detailsOpenFor !== debateId;

  const submitted = allMembersSubmitted(room.teams, room.arguments);
  const waitingForEvaluation = !!debate && isWaitingForEvaluation(debate, submitted, !!room.currentTurn);
  const evaluationTimedOut = useTimeoutFlag(waitingForEvaluation, EVALUATION_TIMEOUT_MS);

  const refresh = () => {
    queryClient.invalidateQueries({ queryKey: roomKeys.activeDebate(groupId) });
    if (debateId !== undefined) queryClient.invalidateQueries({ queryKey: ['debate', debateId] });
  };

  const handleInitializeTurns = async () => {
    try {
      await initializeTurns.mutateAsync();
    } catch (error) {
      console.error('Failed to initialize turns:', error);
      toast.error(errorMessage(error, 'Failed to initialize turns'));
    }
  };

  if (activeDebate.isLoading || room.isLoading) {
    return (
      <div className="min-h-screen bg-gray-100 flex items-center justify-center">
        <div className="text-center">
          <div className="animate-spin rounded-full h-12 w-12 border-b-2 border-blue-500 mx-auto mb-4"></div>
          <p className="text-gray-600">Loading debate...</p>
        </div>
      </div>
    );
  }

  const myTeam = findMyTeam(room.teams, user?.id);
  const myMember = findMyMember(myTeam, user?.id);
  const myVote = findMyVote(room.votes, user?.id);

  return (
    <div className="min-h-screen bg-gray-100">
      <RoomHeader
        onBack={onBack}
        onRefresh={refresh}
        onViewLeaderboard={onViewLeaderboard}
        connectionStatus={connectionStatus}
      />

      <div className="container mx-auto px-4 py-6">
        {!debate ? (
          <NoActiveDebate groupId={groupId} isOwner={isOwner} />
        ) : showResults ? (
          <ResultsView debate={debate} onShowDetails={() => setDetailsOpenFor(debate.id ?? null)} />
        ) : (
          <>
            <DebateSummary debate={debate} voteCount={room.votes.length} />

            {room.teams.length === 0 && (
              <VotingPanel
                groupId={groupId}
                debateId={debate.id as number}
                votes={room.votes}
                myVote={myVote}
                isOwner={isOwner}
              />
            )}

            {room.teams.length > 0 && (
              <>
                <div className="grid grid-cols-1 md:grid-cols-2 gap-4 mb-4">
                  {room.teams.map((team) => (
                    <TeamDisplay key={team.id} team={team} />
                  ))}
                </div>

                {waitingForEvaluation && (
                  <EvaluationBanner timedOut={evaluationTimedOut} onCheckAgain={refresh} />
                )}

                {room.turns.length === 0 && !submitted && (
                  <div className="bg-white shadow-md rounded-lg p-6 mb-4 text-center">
                    <p className="text-gray-600 mb-4">
                      Teams are ready! Initialize turns to begin the debate.
                    </p>
                    <button
                      onClick={handleInitializeTurns}
                      disabled={initializeTurns.isPending}
                      className="bg-blue-500 text-white py-3 px-6 rounded-lg hover:bg-blue-600 transition font-medium disabled:opacity-60"
                    >
                      Start Debate
                    </button>
                  </div>
                )}
              </>
            )}

            {room.currentTurn && !submitted && (
              <TurnIndicator turn={room.currentTurn} isMyTurn={room.isMyTurn} />
            )}

            {room.isMyTurn && myMember && myTeam && !submitted && (
              <ArgumentForm
                onSubmit={submitArgument.mutateAsync}
                wordsAllocated={myMember.wordsAllocated}
                wordsUsed={myMember.wordsUsed}
                teamWordsUsed={myTeam.totalWordsUsed}
                teamWordLimit={myTeam.wordLimit}
              />
            )}

            <ArgumentList arguments={room.arguments} />

            <ChatPanel groupId={groupId} debateId={debate.id} />
          </>
        )}
      </div>
    </div>
  );
}
