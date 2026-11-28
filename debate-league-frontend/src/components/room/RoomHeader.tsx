import { ArrowLeft, RefreshCw, Trophy } from 'lucide-react';
import type { ConnectionStatus } from '../../contexts/connectionStatus';

interface Props {
  onBack: () => void;
  onRefresh: () => void;
  onViewLeaderboard: () => void;
  connectionStatus: ConnectionStatus;
}

const STATUS_TEXT: Record<ConnectionStatus, string | null> = {
  connected: null,
  connecting: 'Connecting to live updates…',
  reconnecting: 'Connection lost, reconnecting…',
  disconnected: 'Live updates are off. Use Refresh to see the latest.',
};

export default function RoomHeader({ onBack, onRefresh, onViewLeaderboard, connectionStatus }: Props) {
  const statusText = STATUS_TEXT[connectionStatus];
  return (
    <div className="bg-white shadow-md">
      <div className="container mx-auto px-4 py-4">
        <div className="flex items-center justify-between">
          <button
            onClick={onBack}
            className="flex items-center gap-2 text-gray-600 hover:text-gray-800 transition"
          >
            <ArrowLeft size={20} />
            Back to Groups
          </button>
          <div className="flex gap-2">
            <button
              onClick={onRefresh}
              className="flex items-center gap-2 px-4 py-2 bg-gray-100 hover:bg-gray-200 rounded-lg transition"
            >
              <RefreshCw size={18} />
              Refresh
            </button>
            <button
              onClick={onViewLeaderboard}
              className="flex items-center gap-2 px-4 py-2 bg-purple-500 text-white hover:bg-purple-600 rounded-lg transition"
            >
              <Trophy size={18} />
              Leaderboard
            </button>
          </div>
        </div>
        {statusText && (
          <p role="status" className="mt-2 text-sm text-amber-700 bg-amber-50 rounded px-3 py-1">
            {statusText}
          </p>
        )}
      </div>
    </div>
  );
}
