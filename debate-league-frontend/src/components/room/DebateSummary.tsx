import { Vote as VoteIcon } from 'lucide-react';
import type { Debate } from '../../api/types';
import { isBeingEvaluated } from '../../utils/debateState';
import { formatDateTime } from '../../utils/dateFormatter';

interface Props {
  debate: Debate;
  voteCount: number;
}

export default function DebateSummary({ debate, voteCount }: Props) {
  return (
    <div className="bg-white shadow-md rounded-lg p-6 mb-4">
      <h1 className="text-3xl font-bold text-gray-800 mb-3">{debate.topic}</h1>
      <div className="flex flex-wrap gap-4 text-sm text-gray-600">
        <span className="bg-gray-100 px-3 py-1 rounded">
          Status:{' '}
          <span className="font-semibold">
            {isBeingEvaluated(debate) ? 'Evaluating…' : debate.status}
          </span>
        </span>
        <span className="bg-gray-100 px-3 py-1 rounded">Ends: {formatDateTime(debate.endDate)}</span>
        <span className="bg-gray-100 px-3 py-1 rounded">
          <VoteIcon size={16} className="inline mr-1" />
          {voteCount} votes
        </span>
      </div>
    </div>
  );
}
