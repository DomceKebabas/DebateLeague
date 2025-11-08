import React, { useState, useEffect } from 'react';
import { Trophy, Target, Award, ArrowLeft } from 'lucide-react';
import { useAuth } from '../contexts/AuthContext';
import { leaderboardService } from '../services/leaderboardService';
import { formatScore } from '../utils/formatters';

export default function LeaderboardScreen({ onBack, groupId = null }) {
  const [activeTab, setActiveTab] = useState(groupId ? 'group' : 'global');
  const [leaderboard, setLeaderboard] = useState([]);
  const [userStats, setUserStats] = useState(null);
  const [loading, setLoading] = useState(true);
  const { user } = useAuth();

  useEffect(() => {
    loadLeaderboard();
    loadUserStats();
  }, [activeTab, groupId]);

  const loadLeaderboard = async () => {
    try {
      setLoading(true);
      const data = activeTab === 'group' && groupId
        ? await leaderboardService.getGroupLeaderboard(groupId)
        : await leaderboardService.getGlobalLeaderboard();
      setLeaderboard(data);
    } catch (err) {
      console.error('Failed to load leaderboard:', err);
    } finally {
      setLoading(false);
    }
  };

  const loadUserStats = async () => {
    if (!user) return;
    try {
      const stats = await leaderboardService.getUserStats(
        user.id, 
        activeTab === 'group' ? groupId : null
      );
      setUserStats(stats);
    } catch (err) {
      console.error('Failed to load user stats:', err);
    }
  };

  const getRankIcon = (rank) => {
    if (rank === 1) return '🥇';
    if (rank === 2) return '🥈';
    if (rank === 3) return '🥉';
    return rank;
  };

  const getRankColor = (rank) => {
    if (rank === 1) return 'bg-yellow-500 text-yellow-900';
    if (rank === 2) return 'bg-gray-400 text-gray-900';
    if (rank === 3) return 'bg-orange-600 text-orange-100';
    return 'bg-gray-600 text-gray-300';
  };

  return (
    <div className="min-h-screen bg-gray-900">
      {/* Header */}
      <div className="bg-gray-800 shadow-lg border-b border-purple-900">
        <div className="max-w-7xl mx-auto px-4 py-4">
          <button onClick={onBack} className="text-purple-400 hover:text-purple-300 mb-2 flex items-center space-x-2">
            <ArrowLeft className="w-4 h-4" />
            <span>Back</span>
          </button>
          <h1 className="text-2xl font-bold text-white">Leaderboard</h1>
        </div>
      </div>

      <div className="max-w-7xl mx-auto px-4 py-8">
        {/* Tabs */}
        {groupId && (
          <div className="flex space-x-2 mb-6">
            <button
              onClick={() => setActiveTab('group')}
              className={`px-6 py-2 rounded-lg font-medium transition ${
                activeTab === 'group'
                  ? 'bg-purple-600 text-white'
                  : 'bg-gray-800 text-gray-300 hover:bg-gray-700'
              }`}
            >
              Group Leaderboard
            </button>
            <button
              onClick={() => setActiveTab('global')}
              className={`px-6 py-2 rounded-lg font-medium transition ${
                activeTab === 'global'
                  ? 'bg-purple-600 text-white'
                  : 'bg-gray-800 text-gray-300 hover:bg-gray-700'
              }`}
            >
              Global Leaderboard
            </button>
          </div>
        )}

        {/* User Stats */}
        {userStats && (
          <div className="grid md:grid-cols-3 gap-4 mb-6">
            <div className="bg-gray-800 border border-gray-700 rounded-lg p-4">
              <div className="flex items-center space-x-2 mb-2">
                <Trophy className="w-5 h-5 text-yellow-400" />
                <span className="text-gray-400 text-sm">Total Wins</span>
              </div>
              <div className="text-3xl font-bold text-white">{userStats.wins || 0}</div>
            </div>
            <div className="bg-gray-800 border border-gray-700 rounded-lg p-4">
              <div className="flex items-center space-x-2 mb-2">
                <Target className="w-5 h-5 text-green-400" />
                <span className="text-gray-400 text-sm">Win Rate</span>
              </div>
              <div className="text-3xl font-bold text-white">
                {userStats.totalDebates > 0 
                  ? Math.round((userStats.wins / userStats.totalDebates) * 100) 
                  : 0}%
              </div>
            </div>
            <div className="bg-gray-800 border border-gray-700 rounded-lg p-4">
              <div className="flex items-center space-x-2 mb-2">
                <Award className="w-5 h-5 text-purple-400" />
                <span className="text-gray-400 text-sm">Avg Score</span>
              </div>
              <div className="text-3xl font-bold text-white">
                {Math.round(userStats.averageScore || 0)}
              </div>
            </div>
          </div>
        )}

        {/* Leaderboard Table */}
        <div className="bg-gray-800 border border-gray-700 rounded-lg overflow-hidden">
          {loading ? (
            <div className="p-12 text-center">
              <div className="animate-spin rounded-full h-12 w-12 border-b-2 border-purple-500 mx-auto"></div>
              <p className="mt-4 text-gray-400">Loading leaderboard...</p>
            </div>
          ) : leaderboard.length === 0 ? (
            <div className="p-12 text-center text-gray-400">
              No leaderboard data yet
            </div>
          ) : (
            <div className="divide-y divide-gray-700">
              {leaderboard.map((entry, index) => {
                const isCurrentUser = user && entry.userId === user.id;
                const rank = index + 1;
                
                return (
                  <div
                    key={entry.userId}
                    className={`flex items-center justify-between p-4 ${
                      isCurrentUser ? 'bg-purple-900 bg-opacity-30' : ''
                    }`}
                  >
                    <div className="flex items-center space-x-4">
                      <div className={`w-10 h-10 rounded-full flex items-center justify-center font-bold ${getRankColor(rank)}`}>
                        {getRankIcon(rank)}
                      </div>
                      <div>
                        <div className="flex items-center space-x-2">
                          <span className="text-white font-semibold">{entry.username}</span>
                          {isCurrentUser && (
                            <span className="text-xs bg-purple-600 text-purple-100 px-2 py-0.5 rounded">
                              You
                            </span>
                          )}
                        </div>
                        <div className="text-sm text-gray-400">
                          {entry.wins} wins • {entry.totalDebates} debates
                        </div>
                      </div>
                    </div>
                    <div className="text-right">
                      <div className="text-xl font-bold text-purple-400">
                        {formatScore(entry.totalScore)}
                      </div>
                      <div className="text-xs text-gray-400">
                        {Math.round(entry.averageScore)} avg
                      </div>
                    </div>
                  </div>
                );
              })}
            </div>
          )}
        </div>
      </div>
    </div>
  );
}
