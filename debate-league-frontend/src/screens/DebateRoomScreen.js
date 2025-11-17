import { useState, useEffect, useRef } from 'react';
import { useAuth } from '../contexts/AuthContext';
import {
  debateService,
  teamService,
  turnService,
  argumentService,
  groupService
} from '../services/api';
import { signalRService } from '../services/signalr';
import Card from '../components/Card';
import Button from '../components/Button';
import Avatar from '../components/Avatar';
import Loader from '../components/Loader';
import Modal from '../components/Modal';
import {
  ArrowLeft,
  ThumbsUp,
  ThumbsDown,
  Clock,
  Users,
  Send,
  Trophy,
  CheckCircle,
  AlertCircle,
  Crown
} from 'lucide-react';
import { formatTimeRemaining, countWords, getErrorMessage } from '../utils/helpers';
import { TEAM_WORD_LIMIT, DEBATE_STATUS } from '../utils/constants';

export default function DebateRoomScreen({ groupId, onBack, onViewLeaderboard }) {
  const { user, token } = useAuth();
  const [loading, setLoading] = useState(true);
  const [group, setGroup] = useState(null);
  const [debate, setDebate] = useState(null);
  const [teams, setTeams] = useState([]);
  const [myTeam, setMyTeam] = useState(null);
  const [currentTurn, setCurrentTurn] = useState(null);
  const [debateArguments, setDebateArguments] = useState([]);
  const [votes, setVotes] = useState([]);

  // Argument form
  const [argumentText, setArgumentText] = useState('');
  const [submitting, setSubmitting] = useState(false);

  // Results modal
  const [showResults, setShowResults] = useState(false);
  const [results, setResults] = useState(null);

  const argumentInputRef = useRef(null);

  useEffect(() => {
    loadData();
    connectSignalR();

    return () => {
      if (debate) {
        signalRService.leaveDebate(debate.id);
      }
      signalRService.disconnect();
    };
  }, [groupId]);

  useEffect(() => {
    if (debate?.status === DEBATE_STATUS.EVALUATED) {
      loadResults();
    }
  }, [debate?.status]);

  const setupSignalRListeners = () => {
    signalRService.onDebateUpdate((updatedDebate) => {
      console.log('Debate updated:', updatedDebate);
      setDebate(updatedDebate);
    });

    signalRService.onNewArgument((argument) => {
      console.log('New argument received:', argument);
      setDebateArguments(prev => [...prev, argument]);
      loadCurrentTurn();
    });

    signalRService.onTurnChanged((turn) => {
      console.log('Turn changed:', turn);
      setCurrentTurn(turn);
    });

    signalRService.onTeamCreated((createdTeams) => {
      console.log('Teams created:', createdTeams);
      setTeams(createdTeams);
      loadMyTeam();
    });

    signalRService.onDebateCompleted(() => {
      console.log('Debate completed');
      loadData();
    });
  };

  const connectSignalR = async () => {
    try {
      // Set up listeners BEFORE connecting
      setupSignalRListeners();
      await signalRService.connect(token);
    } catch (err) {
      console.error('SignalR connection failed:', err);
    }
  };

  const loadData = async () => {
    try {
      setLoading(true);

      // Load group
      console.log('Loading group:', groupId);
      const groupData = await groupService.getGroupById(groupId);
      setGroup(groupData);
      console.log('Group loaded:', groupData);

      // Load active debate for this group
      console.log('Loading active debates for group:', groupId);
      const debates = await debateService.getActiveDebates(groupId);
      console.log('Active debates loaded:', debates);

      if (debates && debates.length > 0) {
        const activeDebate = debates[0];
        console.log('Setting active debate:', activeDebate);
        setDebate(activeDebate);

        // Join debate room via SignalR
        if (signalRService.connection) {
          await signalRService.joinDebate(activeDebate.id);
        }

        // Load votes
        const votesData = await debateService.getDebateVotes(activeDebate.id);
        setVotes(votesData);
        console.log('Votes loaded:', votesData);

        // Load teams, arguments, and turns only if debate has started
        if (activeDebate.status === DEBATE_STATUS.IN_PROGRESS ||
            activeDebate.status === DEBATE_STATUS.COMPLETED ||
            activeDebate.status === DEBATE_STATUS.EVALUATED) {
          await loadTeams(activeDebate.id);
          await loadArguments(activeDebate.id);
          await loadCurrentTurn(activeDebate.id);
        }
      } else {
        console.log('No active debates found for group:', groupId);
        setDebate(null);
      }
    } catch (err) {
      console.error('Failed to load data:', err);
    } finally {
      setLoading(false);
    }
  };

  const loadTeams = async (debateId) => {
    try {
      const teamsData = await teamService.getDebateTeams(debateId || debate.id);
      setTeams(teamsData);
      await loadMyTeam(debateId);
    } catch (err) {
      console.error('Failed to load teams:', err);
    }
  };

  const loadMyTeam = async (debateId) => {
    try {
      const team = await teamService.getMyTeam(debateId || debate.id);
      setMyTeam(team);
    } catch (err) {
      // 404 is expected when teams haven't been created yet
      if (err.response?.status === 404) {
        console.log('No team assigned yet (teams not created)');
        setMyTeam(null);
      } else {
        console.error('Failed to load my team:', err);
      }
    }
  };

  const loadArguments = async (debateId) => {
    try {
      const args = await debateService.getDebateArguments(debateId || debate.id);
      setDebateArguments(args);
    } catch (err) {
      console.error('Failed to load arguments:', err);
    }
  };

  const loadCurrentTurn = async (debateId) => {
    try {
      const turn = await turnService.getCurrentTurn(debateId || debate.id);
      setCurrentTurn(turn);
    } catch (err) {
      // 404 is expected when turns haven't been initialized yet
      if (err.response?.status === 404) {
        console.log('No active turn yet (debate not started)');
        setCurrentTurn(null);
      } else {
        console.error('Failed to load current turn:', err);
      }
    }
  };

  const loadResults = async () => {
    try {
      const result = await debateService.getDebateResult(debate.id);
      setResults(result);
      setShowResults(true);
    } catch (err) {
      console.error('Failed to load results:', err);
    }
  };

  const handleVote = async (isPro) => {
    try {
      await debateService.voteOnDebate(debate.id, isPro);
      await loadData();
    } catch (err) {
      alert(getErrorMessage(err));
    }
  };

  const handleCreateTeams = async () => {
    try {
      const createdTeams = await teamService.createTeamsFromVotes(debate.id);
      setTeams(createdTeams);
      await loadMyTeam();

      // Initialize turns
      await turnService.initializeFirstTurn(debate.id);
      await loadCurrentTurn();

      await loadData();
    } catch (err) {
      alert(getErrorMessage(err));
    }
  };

  const handleDeclineLeadership = async () => {
    if (!myTeam) return;

    try {
      await teamService.declineLeadership(myTeam.id);
      await loadTeams();
    } catch (err) {
      alert(getErrorMessage(err));
    }
  };

  const handleSubmitArgument = async () => {
    if (!argumentText.trim()) return;

    try {
      setSubmitting(true);

      const wordCount = countWords(argumentText);
      const myMember = myTeam.members.find(m => m.userId === user.id);

      if (!myMember) {
        alert('Jūs nesate komandos narys');
        return;
      }

      // Create argument
      await argumentService.createArgument({
        debateRoundId: debate.id,
        userId: user.id,
        content: argumentText,
        teamId: myTeam.id
      });

      // Update word usage
      await teamService.updateWordUsage(myMember.id, myMember.wordsUsed + wordCount);

      // Complete turn
      if (currentTurn) {
        await turnService.completeTurn(currentTurn.id);
      }

      // Reload data
      await loadArguments();
      await loadCurrentTurn();
      await loadTeams();

      setArgumentText('');
    } catch (err) {
      alert(getErrorMessage(err));
    } finally {
      setSubmitting(false);
    }
  };

  const handleSkipTurn = async () => {
    if (!currentTurn) return;

    try {
      await turnService.skipTurn(currentTurn.id);
      await loadCurrentTurn();
    } catch (err) {
      alert(getErrorMessage(err));
    }
  };

  const isMyTurn = () => {
    if (!currentTurn || !myTeam) return false;
    return currentTurn.userId === user.id;
  };

  const hasUserVoted = () => {
    return votes.some(v => v.userId === user.id);
  };

  if (loading) {
    return (
      <div className="min-h-screen bg-gray-50 flex items-center justify-center">
        <Loader text="Kraunamas debatų kambarys..." />
      </div>
    );
  }

  if (!debate) {
    return (
      <div className="min-h-screen bg-gradient-to-br from-green-50 to-yellow-50 p-4">
        <div className="max-w-4xl mx-auto">
          <Button onClick={onBack} variant="ghost" className="mb-4">
            <ArrowLeft size={20} className="mr-2" />
            Atgal
          </Button>

          <Card className="p-12 text-center">
            <AlertCircle size={48} className="mx-auto text-yellow-500 mb-4" />
            <h3 className="text-xl font-semibold text-gray-700 mb-2">
              Šiuo metu nėra aktyvių debatų
            </h3>
            <p className="text-gray-600">
              Debatai atsiras automatiškai kas dieną
            </p>
          </Card>
        </div>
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
                <h1 className="text-2xl font-bold text-gray-900">{group?.name}</h1>
                <p className="text-gray-600 text-sm">
                  Debatas • {debate.status === DEBATE_STATUS.PENDING ? 'Laukiama balsų' :
                    debate.status === DEBATE_STATUS.VOTING ? 'Balsavimas' :
                    debate.status === DEBATE_STATUS.IN_PROGRESS ? 'Vyksta' :
                    debate.status === DEBATE_STATUS.COMPLETED ? 'Baigtas' : 'Vertinimas'}
                </p>
              </div>
            </div>
            <Button
              variant="secondary"
              size="sm"
              onClick={() => onViewLeaderboard(groupId)}
            >
              <Trophy size={16} className="mr-2" />
              Reitingas
            </Button>
          </div>
        </div>
      </div>

      <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-8">
        {/* Question Card */}
        <Card className="p-6 mb-8">
          <h2 className="text-2xl font-bold text-gray-900 mb-2">
            {debate.question?.text || 'Debato klausimas'}
          </h2>
          <div className="flex items-center space-x-4 text-sm text-gray-600">
            <span className="flex items-center">
              <Clock size={16} className="mr-1" />
              Baigiasi: {new Date(debate.endTime).toLocaleDateString('lt-LT')}
            </span>
            <span className="flex items-center">
              <Users size={16} className="mr-1" />
              {votes.length} balsai
            </span>
          </div>
        </Card>

        {/* Voting Phase */}
        {(debate.status === DEBATE_STATUS.PENDING || debate.status === DEBATE_STATUS.VOTING) && (
          <Card className="p-8">
            <h3 className="text-xl font-semibold text-gray-900 mb-6 text-center">
              Balsuokite už savo poziciją
            </h3>

            {!hasUserVoted() ? (
              <div className="flex justify-center space-x-6">
                <button
                  onClick={() => handleVote(true)}
                  className="flex flex-col items-center p-8 bg-green-50 hover:bg-green-100 border-2 border-green-300 rounded-lg transition-all hover:scale-105"
                >
                  <ThumbsUp size={48} className="text-green-600 mb-3" />
                  <span className="text-lg font-semibold text-green-700">UŽ</span>
                </button>

                <button
                  onClick={() => handleVote(false)}
                  className="flex flex-col items-center p-8 bg-red-50 hover:bg-red-100 border-2 border-red-300 rounded-lg transition-all hover:scale-105"
                >
                  <ThumbsDown size={48} className="text-red-600 mb-3" />
                  <span className="text-lg font-semibold text-red-700">PRIEŠ</span>
                </button>
              </div>
            ) : (
              <div className="text-center">
                <CheckCircle size={48} className="mx-auto text-green-500 mb-4" />
                <p className="text-lg text-gray-700">Jūs jau balsavote!</p>
                <p className="text-gray-600 mt-2">Laukiame kitų narių balsų...</p>

                {group?.ownerId === user?.id && votes.length >= 2 && (
                  <Button
                    onClick={handleCreateTeams}
                    className="mt-6"
                  >
                    Pradėti debatus (sukurti komandas)
                  </Button>
                )}
              </div>
            )}
          </Card>
        )}

        {/* Debate Phase */}
        {debate.status === DEBATE_STATUS.IN_PROGRESS && (
          <div className="space-y-6">
            {/* Teams Display */}
            <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
              {teams.map((team) => {
                const isMyTeamCard = team.id === myTeam?.id;
                const totalWords = team.members.reduce((sum, m) => sum + (m.wordsUsed || 0), 0);
                const wordsRemaining = TEAM_WORD_LIMIT - totalWords;

                return (
                  <Card key={team.id} className={`p-6 ${isMyTeamCard ? 'ring-2 ring-green-500' : ''}`}>
                    <div className="flex items-center justify-between mb-4">
                      <h3 className="text-lg font-bold text-gray-900 flex items-center">
                        {team.stance === 'Pro' ? (
                          <ThumbsUp size={20} className="mr-2 text-green-600" />
                        ) : (
                          <ThumbsDown size={20} className="mr-2 text-red-600" />
                        )}
                        Komanda {team.stance === 'Pro' ? 'UŽ' : 'PRIEŠ'}
                        {isMyTeamCard && (
                          <span className="ml-2 text-sm bg-green-100 text-green-700 px-2 py-1 rounded">
                            Jūsų komanda
                          </span>
                        )}
                      </h3>
                    </div>

                    <div className="mb-4">
                      <div className="flex justify-between text-sm mb-1">
                        <span className="text-gray-600">Žodžių likutis</span>
                        <span className={`font-semibold ${wordsRemaining < 100 ? 'text-red-600' : 'text-green-600'}`}>
                          {wordsRemaining} / {TEAM_WORD_LIMIT}
                        </span>
                      </div>
                      <div className="w-full bg-gray-200 rounded-full h-2">
                        <div
                          className={`h-2 rounded-full transition-all ${wordsRemaining < 100 ? 'bg-red-500' : 'bg-green-500'}`}
                          style={{ width: `${(wordsRemaining / TEAM_WORD_LIMIT) * 100}%` }}
                        ></div>
                      </div>
                    </div>

                    <div className="space-y-2">
                      <p className="text-sm font-medium text-gray-700">Nariai:</p>
                      {team.members.map((member) => (
                        <div key={member.id} className="flex items-center justify-between p-2 bg-gray-50 rounded">
                          <div className="flex items-center space-x-2">
                            <Avatar name={member.user?.username} size="sm" />
                            <span className="text-sm">
                              {member.user?.username}
                              {member.isLeader && (
                                <Crown size={14} className="inline ml-1 text-yellow-500" />
                              )}
                            </span>
                          </div>
                          <span className="text-xs text-gray-600">
                            {member.wordsUsed || 0} žodžių
                          </span>
                        </div>
                      ))}
                    </div>

                    {isMyTeamCard && myTeam.members.find(m => m.userId === user.id)?.isLeader &&
                     myTeam.members.length > 1 && (
                      <Button
                        variant="outline"
                        size="sm"
                        onClick={handleDeclineLeadership}
                        className="w-full mt-4"
                      >
                        Atsisakyti vadovo rolės
                      </Button>
                    )}
                  </Card>
                );
              })}
            </div>

            {/* Current Turn Info */}
            {currentTurn && (
              <Card className="p-4 bg-yellow-50 border-2 border-yellow-300">
                <div className="flex items-center justify-between">
                  <div className="flex items-center space-x-3">
                    <Clock size={24} className="text-yellow-600" />
                    <div>
                      <p className="font-semibold text-gray-900">
                        {isMyTurn() ? 'Jūsų eilė!' : `${currentTurn.user?.username} eilė`}
                      </p>
                      <p className="text-sm text-gray-600">
                        {formatTimeRemaining(currentTurn.expiresAt)}
                      </p>
                    </div>
                  </div>
                  {isMyTurn() && (
                    <Button
                      variant="ghost"
                      size="sm"
                      onClick={handleSkipTurn}
                    >
                      Praleisti eilę
                    </Button>
                  )}
                </div>
              </Card>
            )}

            {/* Arguments List */}
            <Card className="p-6">
              <h3 className="text-lg font-semibold text-gray-900 mb-4">
                Argumentai
              </h3>

              {debateArguments.length === 0 ? (
                <p className="text-center text-gray-600 py-8">
                  Dar nėra argumentų. Būkite pirmas!
                </p>
              ) : (
                <div className="space-y-4">
                  {debateArguments.map((arg, index) => {
                    const argTeam = teams.find(t => t.id === arg.teamId);
                    const isProTeam = argTeam?.stance === 'Pro';

                    return (
                      <div
                        key={arg.id}
                        className={`p-4 rounded-lg ${isProTeam ? 'bg-green-50 border-l-4 border-green-500' : 'bg-red-50 border-l-4 border-red-500'}`}
                      >
                        <div className="flex items-start justify-between mb-2">
                          <div className="flex items-center space-x-2">
                            <Avatar name={arg.user?.username} size="sm" />
                            <div>
                              <p className="font-semibold text-gray-900">
                                {arg.user?.username}
                              </p>
                              <p className="text-xs text-gray-600">
                                Komanda {isProTeam ? 'UŽ' : 'PRIEŠ'} • {countWords(arg.content)} žodžių
                              </p>
                            </div>
                          </div>
                          <span className="text-xs text-gray-500">#{index + 1}</span>
                        </div>
                        <p className="text-gray-800 whitespace-pre-wrap">{arg.content}</p>
                      </div>
                    );
                  })}
                </div>
              )}
            </Card>

            {/* Argument Input */}
            {isMyTurn() && (
              <Card className="p-6">
                <h3 className="text-lg font-semibold text-gray-900 mb-4">
                  Jūsų argumentas
                </h3>
                <textarea
                  ref={argumentInputRef}
                  value={argumentText}
                  onChange={(e) => setArgumentText(e.target.value)}
                  placeholder="Įrašykite savo argumentą..."
                  className="w-full px-4 py-3 border border-gray-300 rounded-lg focus:outline-none focus:ring-2 focus:ring-green-500 resize-none"
                  rows={6}
                />
                <div className="flex items-center justify-between mt-4">
                  <span className="text-sm text-gray-600">
                    {countWords(argumentText)} žodžių
                  </span>
                  <Button
                    onClick={handleSubmitArgument}
                    disabled={!argumentText.trim() || submitting}
                  >
                    {submitting ? (
                      <div className="flex items-center">
                        <div className="animate-spin rounded-full h-5 w-5 border-b-2 border-white mr-2"></div>
                        Siunčiama...
                      </div>
                    ) : (
                      <>
                        <Send size={16} className="mr-2" />
                        Pateikti argumentą
                      </>
                    )}
                  </Button>
                </div>
              </Card>
            )}
          </div>
        )}

        {/* Completed/Evaluated Phase */}
        {(debate.status === DEBATE_STATUS.COMPLETED || debate.status === DEBATE_STATUS.EVALUATED) && (
          <Card className="p-8 text-center">
            <CheckCircle size={64} className="mx-auto text-green-500 mb-4" />
            <h3 className="text-2xl font-semibold text-gray-900 mb-2">
              Debatas baigtas!
            </h3>
            <p className="text-gray-600 mb-6">
              {debate.status === DEBATE_STATUS.EVALUATED
                ? 'Rezultatai jau prieinami'
                : 'AI vertina debato rezultatus...'}
            </p>
            {debate.status === DEBATE_STATUS.EVALUATED && (
              <Button onClick={() => setShowResults(true)}>
                Peržiūrėti rezultatus
              </Button>
            )}
          </Card>
        )}
      </div>

      {/* Results Modal */}
      <Modal
        isOpen={showResults}
        onClose={() => setShowResults(false)}
        title="Debato rezultatai"
        size="lg"
      >
        {results && (
          <div className="space-y-6">
            <div className="text-center p-6 bg-gradient-to-r from-green-50 to-yellow-50 rounded-lg">
              <h3 className="text-2xl font-bold text-gray-900 mb-2">
                Laimėjo: Komanda {results.winningTeam}
              </h3>
              <p className="text-gray-600">{results.summary}</p>
            </div>

            <div>
              <h4 className="font-semibold text-gray-900 mb-3">Individualūs įvertinimai:</h4>
              <div className="space-y-3">
                {results.individualEvaluations?.map((evaluation) => (
                  <Card key={evaluation.id} className="p-4">
                    <div className="flex items-center justify-between mb-2">
                      <div className="flex items-center space-x-2">
                        <Avatar name={evaluation.user?.username} size="sm" />
                        <span className="font-medium">{evaluation.user?.username}</span>
                      </div>
                      <span className="text-lg font-bold text-green-600">
                        {evaluation.totalScore}
                      </span>
                    </div>
                    <div className="grid grid-cols-2 gap-2 text-sm">
                      <div>
                        <span className="text-gray-600">Turinys:</span>
                        <span className="ml-2 font-medium">{evaluation.contentScore}</span>
                      </div>
                      <div>
                        <span className="text-gray-600">Struktūra:</span>
                        <span className="ml-2 font-medium">{evaluation.structureScore}</span>
                      </div>
                      <div>
                        <span className="text-gray-600">Stilius:</span>
                        <span className="ml-2 font-medium">{evaluation.styleScore}</span>
                      </div>
                      <div>
                        <span className="text-gray-600">Komandinis darbas:</span>
                        <span className="ml-2 font-medium">{evaluation.teamworkScore}</span>
                      </div>
                    </div>
                    {evaluation.feedback && (
                      <p className="mt-2 text-sm text-gray-600 italic">{evaluation.feedback}</p>
                    )}
                  </Card>
                ))}
              </div>
            </div>

            <div className="flex justify-end space-x-3">
              <Button onClick={() => setShowResults(false)}>
                Uždaryti
              </Button>
              <Button variant="secondary" onClick={() => onViewLeaderboard(groupId)}>
                <Trophy size={16} className="mr-2" />
                Žiūrėti reitingą
              </Button>
            </div>
          </div>
        )}
      </Modal>
    </div>
  );
}
