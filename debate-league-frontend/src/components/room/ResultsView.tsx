import type { Debate } from '../../api/types';
import DebateResults from '../debates/DebateResults';
import { formatDateTime } from '../../utils/dateFormatter';

interface Props {
  debate: Debate;
  onShowDetails: () => void;
}

export default function ResultsView({ debate, onShowDetails }: Props) {
  return (
    <>
      <div className="bg-white shadow-md rounded-lg p-6 mb-4">
        <div className="flex items-center justify-between">
          <div>
            <h1 className="text-3xl font-bold text-gray-800 mb-3">{debate.topic}</h1>
            <div className="flex flex-wrap gap-4 text-sm text-gray-600">
              <span className="bg-green-100 text-green-800 px-3 py-1 rounded font-semibold">
                ✅ Evaluated
              </span>
              <span className="bg-gray-100 px-3 py-1 rounded">
                Ended: {formatDateTime(debate.endDate)}
              </span>
            </div>
          </div>
          <button
            onClick={onShowDetails}
            className="bg-gray-500 text-white px-4 py-2 rounded-lg hover:bg-gray-600 transition"
          >
            View Debate Details
          </button>
        </div>
      </div>
      <DebateResults debateId={debate.id as number} onBack={onShowDetails} />
    </>
  );
}
