import React, { useState, useEffect } from 'react';
import { Clock } from 'lucide-react';
import { formatTimeRemaining } from '../../utils/formatters';

export default function TurnIndicator({ turn, isYourTurn }) {
  const [timeRemaining, setTimeRemaining] = useState('');

  useEffect(() => {
    if (!turn || !turn.turnExpiresAt) return;

    const updateTime = () => {
      setTimeRemaining(formatTimeRemaining(turn.turnExpiresAt));
    };

    updateTime();
    const interval = setInterval(updateTime, 1000);

    return () => clearInterval(interval);
  }, [turn]);

  if (!turn) return null;

  const timeLeftMs = new Date(turn.turnExpiresAt) - new Date();
  const totalTimeMs = new Date(turn.turnExpiresAt) - new Date(turn.turnStartedAt);
  const percentage = Math.max(0, Math.min(100, (timeLeftMs / totalTimeMs) * 100));

  return (
    <div className={`rounded-lg p-4 border ${
      isYourTurn 
        ? 'bg-purple-900 bg-opacity-20 border-purple-700' 
        : 'bg-gray-700 border-gray-600'
    }`}>
      <div className="flex items-center justify-between mb-4">
        <div className="flex items-center space-x-3">
          <Clock className={`w-6 h-6 ${isYourTurn ? 'text-purple-400' : 'text-gray-400'}`} />
          <div>
            <h3 className="font-semibold text-white">
              {isYourTurn ? 'Your Turn to Respond' : `Waiting for ${turn.username}`}
            </h3>
            <p className="text-sm text-gray-400">
              {isYourTurn ? 'Submit your argument' : 'Please wait for your turn'}
            </p>
          </div>
        </div>
        <div className="text-right">
          <div className={`text-2xl font-bold ${
            percentage < 25 ? 'text-red-400' : 
            percentage < 50 ? 'text-orange-400' : 
            'text-purple-400'
          }`}>
            {timeRemaining}
          </div>
          <div className="text-xs text-gray-400">remaining</div>
        </div>
      </div>
      
      {/* Progress Bar */}
      <div className="h-2 bg-gray-600 rounded-full overflow-hidden">
        <div 
          className={`h-full transition-all duration-1000 ${
            percentage < 25 ? 'bg-red-500' : 
            percentage < 50 ? 'bg-orange-500' : 
            'bg-purple-500'
          }`}
          style={{ width: `${percentage}%` }}
        />
      </div>
    </div>
  );
}
