import React, { useEffect, useState, useCallback, useRef } from 'react';
import { useAuth } from '../contexts/AuthContext';
import { useSignalR } from '../contexts/SignalRContext';
import api from '../services/api';
import TeamDisplay from '../components/debates/TeamDisplay';
import TurnIndicator from '../components/debates/TurnIndicator';
import ArgumentForm from '../components/debates/ArgumentForm';
import ArgumentList from '../components/debates/ArgumentList';
import ChatPanel from '../components/chat/ChatPanel';
import DebateResults from '../components/debates/DebateResults';
import { ArrowLeft, Users, Vote, Trophy, RefreshCw, Loader, AlertTriangle } from 'lucide-react';
import { formatDateTime } from '../utils/dateFormatter';

const DebateRoomScreen = ({ groupId, onBack, onViewLeaderboard }) => {
  const { user } = useAuth();
  const { connection } = useSignalR();

  const [debate, setDebate] = useState(null);
  const [teams, setTeams] = useState([]);
  const [currentTurn, setCurrentTurn] = useState(null);
  const [turnHistory, setTurnHistory] = useState([]);
  const [debateArguments, setDebateArguments] = useState([]);
  const [votes, setVotes] = useState([]);
  const [myVote, setMyVote] = useState(null);
  const [loading, setLoading] = useState(true);
  const [isMyTurn, setIsMyTurn] = useState(false);
  const [showCreateDebate, setShowCreateDebate] = useState(false);
  const [newDebateTopic, setNewDebateTopic] = useState('');
  const [showResults, setShowResults] = useState(false);
  const [allMembersSubmitted, setAllMembersSubmitted] = useState(false);
  const [evaluationStartTime, setEvaluationStartTime] = useState(null);
  const [evaluationTimeout, setEvaluationTimeout] = useState(false);
  
  const refreshIntervalRef = useRef(null);

  const fetchDebateData = useCallback(async () => {
    if (!groupId) return;

    try {
      setLoading(true);

      const debatesRes = await api.get(`/Debate/active?groupId=${groupId}`);
      let activeDebates = debatesRes.data || [];

      console.log('📊 Fetched debates:', activeDebates);

      if (activeDebates.length === 0) {
        console.log('No active debates found');
        setDebate(null);
        setTeams([]);
        setCurrentTurn(null);
        setTurnHistory([]);
        setDebateArguments([]);
        setShowResults(false);
        setAllMembersSubmitted(false);
        setEvaluationTimeout(false);
        setEvaluationStartTime(null);
        setLoading(false);
        return;
      }

      const activeDebate = activeDebates[0];
      setDebate(activeDebate);

      console.log(`📊 Debate ${activeDebate.id} status: "${activeDebate.status}"`);

      if (activeDebate.status === 'Evaluated') {
        console.log('✅ Debate is evaluated, showing results');
        setShowResults(true);
        setAllMembersSubmitted(false);
        setEvaluationTimeout(false);
        setEvaluationStartTime(null);
        setLoading(false);
        return;
      }

      setShowResults(false);

      let fetchedTeams = [];
      try {
        const teamsRes = await api.get(`/Team/debate/${activeDebate.id}`);
        fetchedTeams = teamsRes.data || [];
        setTeams(fetchedTeams);
      } catch (err) {
        console.log('No teams yet');
        setTeams([]);
      }

      let fetchedTurnHistory = [];
      try {
        const turnHistoryRes = await api.get(`/Turn/debate/${activeDebate.id}/history`);
        fetchedTurnHistory = turnHistoryRes.data || [];
        setTurnHistory(fetchedTurnHistory);
        console.log(`📜 Turn history: ${fetchedTurnHistory.length} turns`);
      } catch (err) {
        console.log('No turn history yet');
        setTurnHistory([]);
      }

      try {
        const turnRes = await api.get(`/Turn/debate/${activeDebate.id}/current`);
        setCurrentTurn(turnRes.data);
        console.log(`🎯 Current turn: ${turnRes.data?.username || 'none'}`);

        const myTurnRes = await api.get(`/Turn/debate/${activeDebate.id}/is-my-turn`);
        setIsMyTurn(myTurnRes.data?.isYourTurn || false);
      } catch (err) {
        console.log('❌ No current turn');
        setCurrentTurn(null);
        setIsMyTurn(false);
      }

      let fetchedArguments = [];
      try {
        const argsRes = await api.get(`/Debate/${activeDebate.id}/arguments`);
        fetchedArguments = argsRes.data || [];
        setDebateArguments(fetchedArguments);
      } catch (err) {
        console.log('No arguments yet');
        setDebateArguments([]);
      }

      try {
        const votesRes = await api.get(`/Debate/${activeDebate.id}/votes`);
        setVotes(votesRes.data || []);
        const userVote = votesRes.data?.find((v) => v.userId === user?.id);
        setMyVote(userVote);
      } catch (err) {
        console.log('No votes yet');
        setVotes([]);
      }

      if (fetchedTeams.length > 0) {
        const totalMembers = fetchedTeams.reduce((sum, team) => sum + team.members.length, 0);
        const uniqueSubmitters = new Set(fetchedArguments.map(arg => arg.userId)).size;
        const allSubmitted = uniqueSubmitters >= totalMembers && totalMembers > 0;
        
        console.log(`🔍 All submitted check: ${uniqueSubmitters}/${totalMembers} = ${allSubmitted}`);
        setAllMembersSubmitted(allSubmitted);

        if (allSubmitted && !evaluationStartTime) {
          setEvaluationStartTime(Date.now());
          console.log('⏰ Evaluation timer started');
        }
      } else {
        setAllMembersSubmitted(false);
      }

    } catch (error) {
      console.error('Failed to fetch debate data:', error);
      setDebate(null);
      setTeams([]);
      setCurrentTurn(null);
      setTurnHistory([]);
      setDebateArguments([]);
      setShowResults(false);
      setAllMembersSubmitted(false);
    } finally {
      setLoading(false);
    }
  }, [groupId, user]);

  useEffect(() => {
    fetchDebateData();
  }, [fetchDebateData]);

  useEffect(() => {
    if (connection && debate) {
      const handler = (debateIdReceived) => {
        console.log(`📢 Received DebateEvaluated signal for debate ${debateIdReceived}`);
        if (debateIdReceived === debate.id) {
          console.log('✅ Debate evaluated, refreshing...');
          fetchDebateData();
        }
      };

      connection.on('DebateEvaluated', handler);

      return () => {
        connection.off('DebateEvaluated', handler);
      };
    }
  }, [connection, debate, fetchDebateData]);

  useEffect(() => {
    if (!evaluationStartTime || showResults || !allMembersSubmitted) {
      return;
    }

    const checkTimeout = setInterval(() => {
      const elapsed = Date.now() - evaluationStartTime;
      const TIMEOUT_MS = 45000;

      if (elapsed > TIMEOUT_MS) {
        console.log('⏰ Evaluation timeout reached');
        setEvaluationTimeout(true);
        clearInterval(checkTimeout);
      }
    }, 1000);

    return () => clearInterval(checkTimeout);
  }, [evaluationStartTime, showResults, allMembersSubmitted]);

// Auto-refresh - PATAISYTA: Tik kai reikia
useEffect(() => {
  if (refreshIntervalRef.current) {
    clearInterval(refreshIntervalRef.current);
    refreshIntervalRef.current = null;
  }

  // DON'T auto-refresh if:
  if (!debate || debate.status === 'Evaluated' || showResults || teams.length === 0) {
    return;
  }

  // PATAISYTA: Refresh ONLY when all submitted
  if (!allMembersSubmitted) {
    return;
  }

  const refreshInterval = 3000; // Padidinkite į 3 sekundes
  
  console.log(`⏰ Auto-refresh every ${refreshInterval}ms (waiting for evaluation)`);
  
  refreshIntervalRef.current = setInterval(() => {
    console.log('🔄 Auto-refreshing...');
    fetchDebateData();
  }, refreshInterval);

  return () => {
    if (refreshIntervalRef.current) {
      console.log('⏰ Clearing auto-refresh interval');
      clearInterval(refreshIntervalRef.current);
      refreshIntervalRef.current = null;
    }
  };
}, [debate?.id, debate?.status, teams.length, allMembersSubmitted, showResults, fetchDebateData]);
// SVARBU: naudokite debate?.id ir debate?.status vietoj debate

  const handleVote = async (isPro) => {
    if (!debate) return;

    try {
      await api.post(`/Debate/${debate.id}/vote`, { isPro });
      await fetchDebateData();
    } catch (error) {
      console.error('Failed to vote:', error);
      alert(error.response?.data?.message || 'Failed to vote');
    }
  };

  const handleCreateTeams = async () => {
    if (!debate) return;

    try {
      await api.post(`/Team/debate/${debate.id}/create-teams`);
      await fetchDebateData();
    } catch (error) {
      console.error('Failed to create teams:', error);
      alert(error.response?.data?.message || 'Failed to create teams');
    }
  };

  const handleInitializeTurns = async () => {
    if (!debate) return;

    try {
      await api.post(`/Turn/debate/${debate.id}/initialize`);
      await fetchDebateData();
    } catch (error) {
      console.error('Failed to initialize turns:', error);
      alert(error.response?.data?.message || 'Failed to initialize turns');
    }
  };

  const handleArgumentSubmit = async (content) => {
    if (!debate || !user) return;

    try {
      const myTeam = teams.find((t) => t.members.some((m) => m.userId === user.id));
      if (!myTeam) {
        throw new Error('You are not part of any team');
      }

      await api.post('/Argument', {
        debateRoundId: debate.id,
        content,
        isPro: myTeam.isPro,
      });

      await fetchDebateData();
    } catch (error) {
      console.error('Failed to submit argument:', error);
      throw error;
    }
  };

  const handleCreateDebate = async (e) => {
    e.preventDefault();
    if (!newDebateTopic.trim()) return;

    try {
      const startDate = new Date();
      const endDate = new Date();
      endDate.setDate(endDate.getDate() + 7);

      await api.post('/Debate', {
        topic: newDebateTopic,
        groupId: String(groupId),
        startDate: startDate.toISOString(),
        endDate: endDate.toISOString(),
      });

      setNewDebateTopic('');
      setShowCreateDebate(false);
      await fetchDebateData();
    } catch (error) {
      console.error('Failed to create debate:', error);
      alert(error.response?.data?.message || 'Failed to create debate');
    }
  };

  if (loading) {
    return (
      <div className="min-h-screen bg-gray-100 flex items-center justify-center">
        <div className="text-center">
          <div className="animate-spin rounded-full h-12 w-12 border-b-2 border-blue-500 mx-auto mb-4"></div>
          <p className="text-gray-600">Loading debate...</p>
        </div>
      </div>
    );
  }

  const myTeam = teams.find((t) => t.members.some((m) => m.userId === user?.id));
  const myMember = myTeam?.members.find((m) => m.userId === user?.id);

  return (
    <div className="min-h-screen bg-gray-100">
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
                onClick={fetchDebateData}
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
        </div>
      </div>

      <div className="container mx-auto px-4 py-6">
        {!debate ? (
          <div className="bg-white shadow-md rounded-lg p-8 text-center">
            <Users className="mx-auto mb-4 text-gray-400" size={64} />
            <h2 className="text-2xl font-bold text-gray-800 mb-2">No Active Debate</h2>
            <p className="text-gray-600 mb-6">Start a new debate to get the conversation going!</p>

            {showCreateDebate ? (
              <form onSubmit={handleCreateDebate} className="max-w-md mx-auto">
                <input
                  type="text"
                  value={newDebateTopic}
                  onChange={(e) => setNewDebateTopic(e.target.value)}
                  placeholder="Enter debate topic..."
                  className="w-full px-4 py-2 border border-gray-300 rounded-lg mb-4 focus:ring-2 focus:ring-blue-500"
                  autoFocus
                />
                <div className="flex gap-2">
                  <button
                    type="submit"
                    className="flex-1 bg-blue-500 text-white py-2 px-4 rounded-lg hover:bg-blue-600 transition"
                  >
                    Create Debate
                  </button>
                  <button
                    type="button"
                    onClick={() => setShowCreateDebate(false)}
                    className="px-4 py-2 bg-gray-300 text-gray-700 rounded-lg hover:bg-gray-400 transition"
                  >
                    Cancel
                  </button>
                </div>
              </form>
            ) : (
              <button
                onClick={() => setShowCreateDebate(true)}
                className="bg-blue-500 text-white px-6 py-3 rounded-lg hover:bg-blue-600 transition font-medium"
              >
                Create New Debate
              </button>
            )}
          </div>
        ) : showResults ? (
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
                  onClick={() => setShowResults(false)}
                  className="bg-gray-500 text-white px-4 py-2 rounded-lg hover:bg-gray-600 transition"
                >
                  View Debate Details
                </button>
              </div>
            </div>

            <DebateResults debateId={debate.id} onBack={() => setShowResults(false)} />
          </>
        ) : (
          <>
            <div className="bg-white shadow-md rounded-lg p-6 mb-4">
              <h1 className="text-3xl font-bold text-gray-800 mb-3">{debate.topic}</h1>
              <div className="flex flex-wrap gap-4 text-sm text-gray-600">
                <span className="bg-gray-100 px-3 py-1 rounded">
                  Status:{' '}
                  <span className="font-semibold">
                    {['AwaitingEvaluation', 'Evaluating'].includes(debate.status) ? 'Evaluating…' : debate.status}
                  </span>
                </span>
                <span className="bg-gray-100 px-3 py-1 rounded">
                  Ends: {formatDateTime(debate.endDate)}
                </span>
                <span className="bg-gray-100 px-3 py-1 rounded">
                  <Vote size={16} className="inline mr-1" />
                  {votes.length} votes
                </span>
              </div>
            </div>

            {teams.length === 0 && (
              <div className="bg-white shadow-md rounded-lg p-6 mb-4">
                <h3 className="text-xl font-bold text-gray-800 mb-4">Cast Your Vote</h3>
                <p className="text-gray-600 mb-4">
                  Choose your side in this debate. You can't change your vote once submitted.
                </p>
                {myVote ? (
                  <div className="bg-green-50 border-2 border-green-500 rounded-lg p-4">
                    <p className="text-green-700 font-semibold">
                      You voted: <span className="text-xl">{myVote.isPro ? 'PRO' : 'CON'}</span>
                    </p>
                  </div>
                ) : (
                  <div className="flex gap-4">
                    <button
                      onClick={() => handleVote(true)}
                      className="flex-1 bg-green-500 text-white py-4 px-6 rounded-lg hover:bg-green-600 transition font-bold text-lg"
                    >
                      Vote PRO
                    </button>
                    <button
                      onClick={() => handleVote(false)}
                      className="flex-1 bg-red-500 text-white py-4 px-6 rounded-lg hover:bg-red-600 transition font-bold text-lg"
                    >
                      Vote CON
                    </button>
                  </div>
                )}

                {votes.length > 0 && (
                  <div className="mt-4">
                    <button
                      onClick={handleCreateTeams}
                      className="w-full bg-blue-500 text-white py-3 px-6 rounded-lg hover:bg-blue-600 transition font-medium"
                    >
                      Create Teams ({votes.length} votes)
                    </button>
                  </div>
                )}
              </div>
            )}

            {teams.length > 0 && (
              <>
                <div className="grid grid-cols-1 md:grid-cols-2 gap-4 mb-4">
                  {teams.map((team) => (
                    <TeamDisplay key={team.id} team={team} />
                  ))}
                </div>

                {allMembersSubmitted && !currentTurn && (
                  evaluationTimeout ? (
                    <div className="bg-red-500 text-white shadow-lg rounded-lg p-6 mb-4">
                      <div className="flex items-center gap-3 mb-3">
                        <AlertTriangle size={32} />
                        <h3 className="text-xl font-bold">Evaluation Taking Longer Than Expected</h3>
                      </div>
                      <p className="mb-3">The AI evaluation seems to be taking longer than usual. This can happen during high load.</p>
                      <button
                        onClick={fetchDebateData}
                        className="bg-white text-red-500 px-6 py-2 rounded-lg hover:bg-gray-100 transition font-medium"
                      >
                        Check Again
                      </button>
                    </div>
                  ) : (
                    <div className="bg-gradient-to-r from-blue-500 to-purple-600 text-white shadow-lg rounded-lg p-8 mb-4 text-center animate-pulse">
                      <Loader className="mx-auto mb-4 animate-spin" size={48} />
                      <h3 className="text-2xl font-bold mb-2">🤖 AI is Evaluating...</h3>
                      <p className="text-blue-100 mb-4">
                        All arguments have been submitted. Our AI is analyzing the debate and will provide results shortly.
                      </p>
                      <p className="text-sm text-blue-200">
                        This usually takes 10-30 seconds. The page will refresh automatically.
                      </p>
                      <div className="mt-4 flex justify-center gap-2">
                        <div className="w-3 h-3 bg-white rounded-full animate-bounce" style={{ animationDelay: '0ms' }}></div>
                        <div className="w-3 h-3 bg-white rounded-full animate-bounce" style={{ animationDelay: '150ms' }}></div>
                        <div className="w-3 h-3 bg-white rounded-full animate-bounce" style={{ animationDelay: '300ms' }}></div>
                      </div>
                    </div>
                  )
                )}

                {turnHistory.length === 0 && !allMembersSubmitted && (
                  <div className="bg-white shadow-md rounded-lg p-6 mb-4 text-center">
                    <p className="text-gray-600 mb-4">Teams are ready! Initialize turns to begin the debate.</p>
                    <button
                      onClick={handleInitializeTurns}
                      className="bg-blue-500 text-white py-3 px-6 rounded-lg hover:bg-blue-600 transition font-medium"
                    >
                      Start Debate
                    </button>
                  </div>
                )}
              </>
            )}

            {currentTurn && !allMembersSubmitted && <TurnIndicator turn={currentTurn} isMyTurn={isMyTurn} />}

            {isMyTurn && myMember && !allMembersSubmitted && (
              <ArgumentForm
                onSubmit={handleArgumentSubmit}
                wordsAllocated={myMember.wordsAllocated}
                wordsUsed={myMember.wordsUsed}
                teamWordsUsed={myTeam.totalWordsUsed}
                teamWordLimit={myTeam.wordLimit}
              />
            )}

            <ArgumentList arguments={debateArguments} />

            <ChatPanel groupId={groupId} debateId={debate.id} />
          </>
        )}
      </div>
    </div>
  );
};

export default DebateRoomScreen;