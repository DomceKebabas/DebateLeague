import type { Vote } from '../../api/types';
import { useToast } from '../Toast';
import { errorMessage, useCreateTeams, useVote } from '../../api/queries';

interface Props {
  groupId: number;
  debateId: number;
  votes: Vote[];
  myVote: Vote | undefined;
  isOwner: boolean;
}

export default function VotingPanel({ groupId, debateId, votes, myVote, isOwner }: Props) {
  const vote = useVote(groupId, debateId);
  const createTeams = useCreateTeams(groupId, debateId);
  const toast = useToast();

  const handleVote = async (isPro: boolean) => {
    try {
      await vote.mutateAsync(isPro);
    } catch (error) {
      console.error('Failed to vote:', error);
      toast.error(errorMessage(error, 'Failed to vote'));
    }
  };

  const handleCreateTeams = async () => {
    try {
      await createTeams.mutateAsync();
    } catch (error) {
      console.error('Failed to create teams:', error);
      toast.error(errorMessage(error, 'Failed to create teams'));
    }
  };

  return (
    <div className="bg-white shadow-md rounded-lg p-6 mb-4">
      <h3 className="text-xl font-bold text-gray-800 mb-4">Cast Your Vote</h3>
      <p className="text-gray-600 mb-4">
        Choose your side in this debate. You cannot change your vote once submitted.
      </p>
      {myVote ? (
        <div className="bg-green-50 border-2 border-green-500 rounded-lg p-4">
          <p className="text-green-700 font-semibold">
            You voted: <span className="text-xl">{myVote.isPro ? 'PRO' : 'CON'}</span>
          </p>
        </div>
      ) : (
        <div className="flex gap-4">
          <button
            onClick={() => handleVote(true)}
            disabled={vote.isPending}
            className="flex-1 bg-green-500 text-white py-4 px-6 rounded-lg hover:bg-green-600 transition font-bold text-lg disabled:opacity-60"
          >
            Vote PRO
          </button>
          <button
            onClick={() => handleVote(false)}
            disabled={vote.isPending}
            className="flex-1 bg-red-500 text-white py-4 px-6 rounded-lg hover:bg-red-600 transition font-bold text-lg disabled:opacity-60"
          >
            Vote CON
          </button>
        </div>
      )}

      {isOwner && votes.length > 0 && (
        <div className="mt-4">
          <button
            onClick={handleCreateTeams}
            disabled={createTeams.isPending}
            className="w-full bg-blue-500 text-white py-3 px-6 rounded-lg hover:bg-blue-600 transition font-medium disabled:opacity-60"
          >
            Create Teams ({votes.length} votes)
          </button>
        </div>
      )}
      {!isOwner && votes.length > 0 && (
        <p className="mt-4 text-sm text-gray-500">
          The group owner creates the teams once voting is done.
        </p>
      )}
    </div>
  );
}
