import React, { useEffect, useState } from 'react';
import { Clock, User } from 'lucide-react';

const TurnIndicator = ({ turn, isMyTurn }) => {
  const [timeRemaining, setTimeRemaining] = useState('');

  useEffect(() => {
    const updateTimer = () => {
      const now = new Date().getTime();
      const expires = new Date(turn.turnExpiresAt).getTime();
      const diff = expires - now;

      if (diff <= 0) {
        setTimeRemaining('Time expired');
        return;
      }

      const hours = Math.floor(diff / (1000 * 60 * 60));
      const minutes = Math.floor((diff % (1000 * 60 * 60)) / (1000 * 60));
      const seconds = Math.floor((diff % (1000 * 60)) / 1000);

      setTimeRemaining(`${hours}h ${minutes}m ${seconds}s`);
    };

    updateTimer();
    const interval = setInterval(updateTimer, 1000);

    return () => clearInterval(interval);
  }, [turn.turnExpiresAt]);

  const bgColor = isMyTurn
    ? 'bg-gradient-to-r from-blue-500 to-blue-600'
    : 'bg-gradient-to-r from-gray-500 to-gray-600';
  const sideColor = turn.isPro ? 'text-green-300' : 'text-red-300';

  return (
    <div className={`${bgColor} text-white p-6 rounded-lg shadow-lg mb-4 animate-pulse-slow`}>
      <div className="flex items-center justify-between">
        <div className="flex-1">
          <div className="text-sm opacity-90 mb-1 flex items-center gap-2">
            <span className="bg-white bg-opacity-20 px-2 py-1 rounded">
              Turn #{turn.turnNumber}
            </span>
            {turn.isLeaderTurn && (
              <span className="bg-yellow-400 text-yellow-900 px-2 py-1 rounded text-xs font-semibold">
                Leader Turn
              </span>
            )}
          </div>
          <div className="flex items-center gap-3">
            <User size={32} />
            <div>
              <div className="text-2xl font-bold">
                {isMyTurn ? "It's your turn!" : `${turn.username}'s turn`}
              </div>
              <div className={`text-sm font-semibold ${sideColor}`}>
                {turn.isPro ? 'PRO' : 'CON'} side
              </div>
            </div>
          </div>
        </div>
        <div className="text-right">
          <div className="flex items-center gap-2 justify-end mb-1">
            <Clock size={20} />
            <div className="text-sm opacity-90">Time Remaining</div>
          </div>
          <div className="text-4xl font-bold tabular-nums">{timeRemaining}</div>
        </div>
      </div>
      {isMyTurn && (
        <div className="mt-3 bg-white bg-opacity-20 px-4 py-2 rounded text-center">
          <p className="text-sm font-medium">Submit your argument below before time runs out!</p>
        </div>
      )}
    </div>
  );
};

export default TurnIndicator;
