import React from 'react';
import { Users, Crown } from 'lucide-react';

const TeamDisplay = ({ team }) => {
  const bgColor = team.isPro ? 'bg-green-50 border-green-500' : 'bg-red-50 border-red-500';
  const textColor = team.isPro ? 'text-green-700' : 'text-red-700';
  const progressColor = team.isPro ? 'bg-green-500' : 'bg-red-500';

  return (
    <div className={`border-2 rounded-lg p-4 ${bgColor}`}>
      <div className="flex items-center gap-2 mb-3">
        <Users className={textColor} size={24} />
        <h2 className={`text-2xl font-bold ${textColor}`}>
          {team.isPro ? 'PRO Team' : 'CON Team'}
        </h2>
      </div>

      {/* Word Usage */}
      <div className="mb-4">
        <div className="flex justify-between text-sm mb-1">
          <span className="font-medium">Team Words</span>
          <span className="font-semibold">
            {team.totalWordsUsed} / {team.wordLimit}
          </span>
        </div>
        <div className="w-full bg-gray-200 rounded-full h-2.5">
          <div
            className={`${progressColor} h-2.5 rounded-full transition-all duration-300`}
            style={{ width: `${Math.min((team.totalWordsUsed / team.wordLimit) * 100, 100)}%` }}
          />
        </div>
      </div>

      {/* Members List */}
      <div className="space-y-2">
        <h3 className="text-sm font-semibold text-gray-700 mb-2">Team Members</h3>
        {team.members && team.members.length > 0 ? (
          team.members
            .sort((a, b) => a.turnOrder - b.turnOrder)
            .map((member) => (
              <div
                key={member.id}
                className="bg-white p-3 rounded shadow-sm hover:shadow-md transition-shadow"
              >
                <div className="flex items-center justify-between">
                  <div className="flex items-center gap-2">
                    <span className="font-semibold text-gray-800">{member.username}</span>
                    {member.isLeader && (
                      <span className="flex items-center gap-1 text-xs bg-yellow-400 text-yellow-900 px-2 py-1 rounded">
                        <Crown size={12} />
                        Leader
                      </span>
                    )}
                    <span className="text-xs text-gray-500 bg-gray-100 px-2 py-1 rounded">
                      Turn #{member.turnOrder}
                    </span>
                  </div>
                  <div className="text-sm text-gray-600">
                    <span className="font-medium">{member.wordsUsed}</span>
                    <span className="text-gray-400"> / </span>
                    <span>{member.wordsAllocated}</span>
                  </div>
                </div>
              </div>
            ))
        ) : (
          <p className="text-sm text-gray-500 italic">No members yet</p>
        )}
      </div>
    </div>
  );
};

export default TeamDisplay;
