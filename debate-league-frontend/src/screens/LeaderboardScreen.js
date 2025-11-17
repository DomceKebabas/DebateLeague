import { useState, useEffect } from 'react';
import { useAuth } from '../contexts/AuthContext';
import { leaderboardService, groupService } from '../services/api';
import Card from '../components/Card';
import Button from '../components/Button';
import Avatar from '../components/Avatar';
import Loader from '../components/Loader';
import { ArrowLeft, Trophy, Medal, Award, TrendingUp } from 'lucide-react';
import { getErrorMessage } from '../utils/helpers';

export default function LeaderboardScreen({ groupId = null, onBack }) {
  const { user } = useAuth();
  const [loading, setLoading] = useState(true);
  const [leaderboard, setLeaderboard] = useState([]);
  const [myStats, setMyStats] = useState(null);
  const [group, setGroup] = useState(null);
  const [view, setView] = useState(groupId ? 'group' : 'global');

  useEffect(() => {
    loadData();
  }, [view, groupId]);

  const loadData = async () => {
    try {
      setLoading(true);

      // Load group info if groupId provided
      if (groupId && !group) {
        const groupData = await groupService.getGroupById(groupId);
        setGroup(groupData);
      }

      // Load leaderboard
      if (view === 'global') {
        const data = await leaderboardService.getGlobalLeaderboard(100);
        setLeaderboard(data);
      } else if (groupId) {
        const data = await leaderboardService.getGroupLeaderboard(groupId, 100);
        setLeaderboard(data);
      }

      // Load user stats
      const stats = await leaderboardService.getUserStats(
        user.id,
        view === 'group' ? groupId : null
      );
      setMyStats(stats);
    } catch (err) {
      console.error('Failed to load leaderboard:', err);
    } finally {
      setLoading(false);
    }
  };

  const getRankIcon = (rank) => {
    if (rank === 1) return <Trophy className="text-yellow-500" size={24} />;
    if (rank === 2) return <Medal className="text-gray-400" size={24} />;
    if (rank === 3) return <Medal className="text-orange-600" size={24} />;
    return null;
  };

  const getRankColor = (rank) => {
    if (rank === 1) return 'bg-gradient-to-r from-yellow-50 to-yellow-100 border-yellow-300';
    if (rank === 2) return 'bg-gradient-to-r from-gray-50 to-gray-100 border-gray-300';
    if (rank === 3) return 'bg-gradient-to-r from-orange-50 to-orange-100 border-orange-300';
    return 'bg-white border-gray-200';
  };

  if (loading) {
    return (
      <div className="min-h-screen bg-gray-50 flex items-center justify-center">
        <Loader text="Kraunamas reitingas..." />
      </div>
    );
  }

  return (
    <div className="min-h-screen bg-gradient-to-br from-green-50 to-yellow-50">
      {/* Header */}
      <div className="bg-white shadow">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-4">
          <div className="flex items-center justify-between">
            <div className="flex items-center space-x-4">
              <Button onClick={onBack} variant="ghost" size="sm">
                <ArrowLeft size={20} />
              </Button>
              <div>
                <h1 className="text-2xl font-bold text-gray-900">Reitingas</h1>
                <p className="text-gray-600 text-sm">
                  {view === 'global' ? 'Globalus reitingas' : group?.name || 'Grupės reitingas'}
                </p>
              </div>
            </div>

            {groupId && (
              <div className="flex space-x-2">
                <Button
                  variant={view === 'group' ? 'primary' : 'outline'}
                  size="sm"
                  onClick={() => setView('group')}
                >
                  Grupė
                </Button>
                <Button
                  variant={view === 'global' ? 'primary' : 'outline'}
                  size="sm"
                  onClick={() => setView('global')}
                >
                  Globalus
                </Button>
              </div>
            )}
          </div>
        </div>
      </div>

      <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-8">
        {/* My Stats Card */}
        {myStats && (
          <Card className="p-6 mb-8 bg-gradient-to-r from-green-500 to-green-600 text-white">
            <div className="flex items-center justify-between">
              <div className="flex items-center space-x-4">
                <Avatar name={user.username || user.email} size="xl" />
                <div>
                  <h3 className="text-xl font-bold">Jūsų statistika</h3>
                  <p className="text-green-100">
                    {user.firstName} {user.lastName}
                  </p>
                </div>
              </div>

              <div className="flex space-x-8">
                <div className="text-center">
                  <div className="text-3xl font-bold">{myStats.wins || 0}</div>
                  <div className="text-sm text-green-100">Laimėjimai</div>
                </div>
                <div className="text-center">
                  <div className="text-3xl font-bold">{myStats.totalDebates || 0}</div>
                  <div className="text-sm text-green-100">Debatai</div>
                </div>
                <div className="text-center">
                  <div className="text-3xl font-bold">
                    {myStats.totalDebates > 0
                      ? Math.round((myStats.wins / myStats.totalDebates) * 100)
                      : 0}%
                  </div>
                  <div className="text-sm text-green-100">Laimėjimo %</div>
                </div>
                <div className="text-center">
                  <div className="text-3xl font-bold">{myStats.averageScore?.toFixed(1) || '0.0'}</div>
                  <div className="text-sm text-green-100">Vid. įvertinimas</div>
                </div>
              </div>
            </div>
          </Card>
        )}

        {/* Leaderboard */}
        <Card className="overflow-hidden">
          <div className="p-6 border-b border-gray-200">
            <h2 className="text-xl font-semibold text-gray-900 flex items-center">
              <Trophy className="mr-2 text-yellow-500" size={24} />
              Top debatų dalyviai
            </h2>
          </div>

          {leaderboard.length === 0 ? (
            <div className="p-12 text-center">
              <Award size={48} className="mx-auto text-gray-400 mb-4" />
              <p className="text-gray-600">Dar nėra įrašų reitinge</p>
            </div>
          ) : (
            <div className="divide-y divide-gray-200">
              {leaderboard.map((entry, index) => {
                const rank = index + 1;
                const isCurrentUser = entry.userId === user.id;

                return (
                  <div
                    key={entry.userId}
                    className={`p-4 flex items-center justify-between transition-all hover:bg-gray-50 ${
                      isCurrentUser ? 'bg-green-50' : ''
                    } ${rank <= 3 ? getRankColor(rank) + ' border-2' : ''}`}
                  >
                    <div className="flex items-center space-x-4 flex-1">
                      {/* Rank */}
                      <div className="w-12 text-center">
                        {getRankIcon(rank) || (
                          <span className="text-xl font-bold text-gray-600">#{rank}</span>
                        )}
                      </div>

                      {/* User Info */}
                      <Avatar name={entry.username} size="lg" />
                      <div className="flex-1">
                        <div className="flex items-center space-x-2">
                          <h4 className="font-semibold text-gray-900">
                            {entry.username}
                            {isCurrentUser && (
                              <span className="ml-2 text-xs bg-green-100 text-green-700 px-2 py-1 rounded">
                                Jūs
                              </span>
                            )}
                          </h4>
                        </div>
                        <p className="text-sm text-gray-600">
                          {entry.totalScore?.toFixed(1) || '0.0'} taškai
                        </p>
                      </div>

                      {/* Stats */}
                      <div className="hidden md:flex items-center space-x-6">
                        <div className="text-center">
                          <div className="text-lg font-bold text-green-600">
                            {entry.wins || 0}
                          </div>
                          <div className="text-xs text-gray-600">Laimėjimai</div>
                        </div>

                        <div className="text-center">
                          <div className="text-lg font-bold text-gray-700">
                            {entry.totalDebates || 0}
                          </div>
                          <div className="text-xs text-gray-600">Debatai</div>
                        </div>

                        <div className="text-center">
                          <div className="text-lg font-bold text-blue-600">
                            {entry.totalDebates > 0
                              ? Math.round((entry.wins / entry.totalDebates) * 100)
                              : 0}%
                          </div>
                          <div className="text-xs text-gray-600">Efektyvumas</div>
                        </div>

                        <div className="text-center">
                          <div className="text-lg font-bold text-yellow-600">
                            {entry.averageScore?.toFixed(1) || '0.0'}
                          </div>
                          <div className="text-xs text-gray-600">Vid. įvert.</div>
                        </div>
                      </div>

                      {/* Trend Indicator */}
                      {entry.recentPerformance && (
                        <div className="text-green-500">
                          <TrendingUp size={20} />
                        </div>
                      )}
                    </div>
                  </div>
                );
              })}
            </div>
          )}
        </Card>

        {/* Legend */}
        <div className="mt-6 text-center text-sm text-gray-600">
          <p>Reitingas skaičiuojamas pagal laimėjimus ir vidutinį AI įvertinimą</p>
        </div>
      </div>
    </div>
  );
}
