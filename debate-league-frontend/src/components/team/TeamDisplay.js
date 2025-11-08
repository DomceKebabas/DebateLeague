import React from 'react';
import { Crown } from 'lucide-react';
import { WORD_LIMITS } from '../../utils/constants';
import { getWordLimitPercentage } from '../../utils/wordCounter';

export default function TeamDisplay({ team, isUserTeam = false }) {
  const wordPercentage = getWordLimitPercentage(team.totalWordsUsed, team.wordLimit || WORD_LIMITS.TEAM_TOTAL);
  
  const bgColor = team.isPro 
    ? 'bg-green-900 bg-opacity-20 border-green-700' 
    : 'bg-red-900 bg-opacity-20 border-red-700';
    
  const accentColor = team.isPro ? 'text-green-400' : 'text-red-400';
  const barColor = team.isPro ? 'bg-green-500' : 'bg-red-500';

  return (
    <div className={`border rounded-lg p-4 ${bgColor} ${isUserTeam ? 'ring-2 ring-purple-500' : ''}`}>
      {/* Header */}
      <div className="flex items-center justify-between mb-4">
        <h3 className={`text-xl font-bold ${accentColor}`}>
          {team.isPro ? 'PRO' : 'CON'} Team
        </h3>
        <div className={`text-sm ${accentColor}`}>
          <span className="font-semibold">{team.totalWordsUsed || 0}</span> / {team.wordLimit || WORD_LIMITS.TEAM_TOTAL} words
        </div>
      </div>

      {/* Word Usage Bar */}
      <div className="mb-4">
        <div className="h-2 bg-gray-700 rounded-full overflow-hidden">
          <div 
            className={`h-full ${barColor} transition-all duration-300`}
            style={{ width: `${Math.min(100, wordPercentage)}%` }}
          />
        </div>
      </div>

      {/* Team Members */}
      <div className="space-y-2">
        {team.members && team.members.map(member => (
          <div key={member.id} className="bg-gray-800 rounded-lg p-3">
            <div className="flex items-center justify-between">
              <div className="flex items-center space-x-2">
                {member.isLeader && <Crown className="w-4 h-4 text-yellow-400" />}
                <span className="text-white font-medium">{member.username}</span>
                {member.isLeader && (
                  <span className="text-xs bg-yellow-900 text-yellow-300 px-2 py-0.5 rounded">
                    Leader
                  </span>
                )}
              </div>
              <div className="text-sm text-gray-400">
                {member.wordsUsed || 0} / {member.wordsAllocated || WORD_LIMITS.DEFAULT_PER_MEMBER} words
              </div>
            </div>
            <div className="mt-2 flex items-center space-x-2">
              <span className="text-xs text-gray-400">Turn #{member.turnOrder}</span>
              <div className="flex-1 h-1 bg-gray-700 rounded-full overflow-hidden">
                <div 
                  className={barColor}
                  style={{ 
                    width: `${getWordLimitPercentage(
                      member.wordsUsed || 0, 
                      member.wordsAllocated || WORD_LIMITS.DEFAULT_PER_MEMBER
                    )}%` 
                  }}
                />
              </div>
            </div>
          </div>
        ))}
      </div>
    </div>
  );
}
