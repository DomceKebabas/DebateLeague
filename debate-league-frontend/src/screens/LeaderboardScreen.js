import React, { useState, useEffect } from 'react';
import { useAuth } from '../contexts/AuthContext';
import api from '../services/api';
import { ArrowLeft, Trophy, Medal, Award, TrendingUp } from 'lucide-react';

const LeaderboardScreen = ({ groupId, onBack }) => {
  const { user } = useAuth();
  const [leaderboard, setLeaderboard] = useState([]);
  const [myStats, setMyStats] = useState(null);
  const [loading, setLoading] = useState(true);
  const [view, setView] = useState(groupId ? 'group' : 'global');

  useEffect(() => {
    fetchLeaderboard();
  }, [view, groupId]);

  const fetchLeaderboard = async () => {
    try {
      setLoading(true);

      // Fetch leaderboard
      const endpoint =
        view === 'global'
          ? '/Leaderboard/global?top=100'
          : `/Leaderboard/group/${groupId}?top=100`;
      const response = await api.get(endpoint);
      setLeaderboard(response.data || []);

      // Fetch user stats
      if (user) {
        const statsEndpoint = groupId
          ? `/Leaderboard/user/${user.id}/stats?groupId=${groupId}`
          : `/Leaderboard/user/${user.id}/stats`;
        try {
          const statsResponse = await api.get(statsEndpoint);
          setMyStats(statsResponse.data);
        } catch (err) {
          console.log('No stats available');
        }
      }
    } catch (error) {
      console.error('Failed to fetch leaderboard:', error);
    } finally {
      setLoading(false);
    }
  };

  const getRankIcon = (rank) => {
    if (rank === 1) return <Trophy className="text-yellow-500" size={24} />;
    if (rank === 2) return <Medal className="text-gray-400" size={24} />;
    if (rank === 3) return <Medal className="text-orange-400" size={24} />;
    return <Award className="text-blue-500" size={20} />;
  };

  const getRankColor = (rank) => {
    if (rank === 1) return 'bg-gradient-to-r from-yellow-100 to-yellow-200 border-yellow-400';
    if (rank === 2) return 'bg-gradient-to-r from-gray-100 to-gray-200 border-gray-400';
    if (rank === 3) return 'bg-gradient-to-r from-orange-100 to-orange-200 border-orange-400';
    return 'bg-white border-gray-200';
  };

  if (loading) {
    return (
      <div className="min-h-screen bg-gray-100 flex items-center justify-center">
        <div className="text-center">
          <div className="animate-spin rounded-full h-12 w-12 border-b-2 border-blue-500 mx-auto mb-4"></div>
          <p className="text-gray-600">Loading leaderboard...</p>
        </div>
      </div>
    );
  }

  return (
    <div className="min-h-screen bg-gray-100">
      {/* Header */}
      <div className="bg-white shadow-md">
        <div className="container mx-auto px-4 py-4">
          <div className="flex items-center justify-between">
            <button
              onClick={onBack}
              className="flex items-center gap-2 text-gray-600 hover:text-gray-800 transition"
            >
              <ArrowLeft size={20} />
              Back
            </button>
            <div className="flex items-center gap-2">
              <Trophy className="text-yellow-500" size={28} />
              <h1 className="text-2xl font-bold text-gray-800">Leaderboard</h1>
            </div>
            <div className="w-20"></div>
          </div>
        </div>
      </div>

      <div className="container mx-auto px-4 py-6">
        {/* View Toggle */}
        {groupId && (
          <div className="mb-6 bg-white rounded-lg p-2 shadow-md inline-flex">
            <button
              onClick={() => setView('group')}
              className={`px-6 py-2 rounded-lg transition font-medium ${
                view === 'group'
                  ? 'bg-blue-500 text-white'
                  : 'text-gray-600 hover:bg-gray-100'
              }`}
            >
              Group
            </button>
            <button
              onClick={() => setView('global')}
              className={`px-6 py-2 rounded-lg transition font-medium ${
                view === 'global'
                  ? 'bg-blue-500 text-white'
                  : 'text-gray-600 hover:bg-gray-100'
              }`}
            >
              Global
            </button>
          </div>
        )}

        {/* My Stats Card */}
        {myStats && (
          <div className="bg-gradient-to-r from-blue-500 to-purple-600 text-white rounded-lg shadow-lg p-6 mb-6">
            <div className="flex items-center gap-3 mb-4">
              <TrendingUp size={32} />
              <div>
                <h2 className="text-2xl font-bold">Your Stats</h2>
                <p className="text-blue-100">
                  {view === 'global' ? 'Global Ranking' : 'Group Ranking'}
                </p>
              </div>
            </div>
            <div className="grid grid-cols-2 md:grid-cols-4 gap-4">
              <div className="bg-white bg-opacity-20 rounded-lg p-3">
                <div className="text-sm opacity-90">Rank</div>
                <div className="text-3xl font-bold">#{myStats.rank || 'N/A'}</div>
              </div>
              <div className="bg-white bg-opacity-20 rounded-lg p-3">
                <div className="text-sm opacity-90">Total Score</div>
                <div className="text-3xl font-bold">{myStats.totalScore || 0}</div>
              </div>
              <div className="bg-white bg-opacity-20 rounded-lg p-3">
                <div className="text-sm opacity-90">Wins / Losses</div>
                <div className="text-3xl font-bold">
                  {myStats.wins || 0} / {myStats.losses || 0}
                </div>
              </div>
              <div className="bg-white bg-opacity-20 rounded-lg p-3">
                <div className="text-sm opacity-90">Win Rate</div>
                <div className="text-3xl font-bold">
                  {myStats.winRate ? `${(myStats.winRate * 100).toFixed(0)}%` : '0%'}
                </div>
              </div>
            </div>
          </div>
        )}

        {/* Leaderboard Table */}
        <div className="bg-white shadow-md rounded-lg overflow-hidden">
          <div className="overflow-x-auto">
            <table className="w-full">
              <thead className="bg-gray-50 border-b-2 border-gray-200">
                <tr>
                  <th className="px-6 py-4 text-left text-sm font-bold text-gray-700">Rank</th>
                  <th className="px-6 py-4 text-left text-sm font-bold text-gray-700">Player</th>
                  <th className="px-6 py-4 text-right text-sm font-bold text-gray-700">Score</th>
                  <th className="px-6 py-4 text-center text-sm font-bold text-gray-700">W/L</th>
                  <th className="px-6 py-4 text-right text-sm font-bold text-gray-700">Win Rate</th>
                  <th className="px-6 py-4 text-right text-sm font-bold text-gray-700">Avg Score</th>
                </tr>
              </thead>
              <tbody>
                {leaderboard.length === 0 ? (
                  <tr>
                    <td colSpan="6" className="text-center py-8 text-gray-500">
                      No leaderboard data available
                    </td>
                  </tr>
                ) : (
                  leaderboard.map((entry, index) => {
                    const rank = entry.rank || index + 1;
                    const isCurrentUser = entry.userId === user?.id;
                    return (
                      <tr
                        key={entry.userId || index}
                        className={`border-b ${getRankColor(rank)} ${
                          isCurrentUser ? 'border-2 border-blue-500' : 'border-gray-100'
                        } hover:bg-opacity-80 transition`}
                      >
                        <td className="px-6 py-4">
                          <div className="flex items-center gap-2">
                            {getRankIcon(rank)}
                            <span className="font-bold text-lg">#{rank}</span>
                          </div>
                        </td>
                        <td className="px-6 py-4">
                          <div className="font-semibold text-gray-800">
                            {entry.username}
                            {isCurrentUser && (
                              <span className="ml-2 text-xs bg-blue-500 text-white px-2 py-1 rounded">
                                You
                              </span>
                            )}
                          </div>
                        </td>
                        <td className="px-6 py-4 text-right">
                          <span className="text-lg font-bold text-blue-600">
                            {entry.totalScore || 0}
                          </span>
                        </td>
                        <td className="px-6 py-4 text-center">
                          <span className="text-green-600 font-semibold">{entry.wins || 0}</span>
                          <span className="text-gray-400 mx-1">/</span>
                          <span className="text-red-600 font-semibold">{entry.losses || 0}</span>
                        </td>
                        <td className="px-6 py-4 text-right">
                          <span className="font-medium">
                            {entry.winRate ? `${(entry.winRate * 100).toFixed(1)}%` : '0%'}
                          </span>
                        </td>
                        <td className="px-6 py-4 text-right">
                          <span className="font-medium text-purple-600">
                            {entry.averageScore ? entry.averageScore.toFixed(1) : '0'}
                          </span>
                        </td>
                      </tr>
                    );
                  })
                )}
              </tbody>
            </table>
          </div>
        </div>
      </div>
    </div>
  );
};

export default LeaderboardScreen;
