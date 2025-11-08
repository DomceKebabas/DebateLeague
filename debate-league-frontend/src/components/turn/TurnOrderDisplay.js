import React from 'react';
import { Crown, Check, Clock } from 'lucide-react';
import { TURN_STATUS } from '../../utils/constants';

export default function TurnOrderDisplay({ turns, currentTurnId }) {
  return (
    <div className="bg-gray-700 rounded-lg p-4">
      <h3 className="font-semibold text-white mb-4">Debate Order</h3>
      <div className="space-y-3">
        {turns.map((turn, idx) => {
          const isActive = turn.id === currentTurnId;
          const status = turn.isCompleted ? TURN_STATUS.COMPLETED :
                        turn.isSkipped ? TURN_STATUS.SKIPPED :
                        isActive ? TURN_STATUS.ACTIVE :
                        TURN_STATUS.WAITING;

          return (
            <div 
              key={turn.id}
              className={`flex items-center justify-between p-3 rounded-lg transition ${
                status === TURN_STATUS.COMPLETED ? 'bg-gray-600' :
                status === TURN_STATUS.ACTIVE ? 'bg-purple-900 bg-opacity-30 border border-purple-500' :
                status === TURN_STATUS.SKIPPED ? 'bg-gray-800 opacity-50' :
                'bg-gray-800'
              }`}
            >
              <div className="flex items-center space-x-3">
                <span className="text-gray-400 font-mono text-sm">#{turn.turnNumber}</span>
                <span className={`px-2 py-0.5 rounded text-xs font-semibold ${
                  turn.isPro ? 'bg-green-900 text-green-300' : 'bg-red-900 text-red-300'
                }`}>
                  {turn.isPro ? 'PRO' : 'CON'}
                </span>
                {turn.isLeaderTurn && <Crown className="w-4 h-4 text-yellow-400" />}
                <span className="text-white">{turn.username}</span>
                {turn.isSkipped && (
                  <span className="text-xs text-orange-400">(skipped)</span>
                )}
              </div>
              <div className="flex items-center space-x-2">
                {status === TURN_STATUS.COMPLETED && (
                  <Check className="w-5 h-5 text-green-400" />
                )}
                {status === TURN_STATUS.ACTIVE && (
                  <span className="text-purple-400 text-sm font-semibold">Active</span>
                )}
                {status === TURN_STATUS.WAITING && (
                  <Clock className="w-5 h-5 text-gray-500" />
                )}
              </div>
            </div>
          );
        })}
      </div>
    </div>
  );
}
