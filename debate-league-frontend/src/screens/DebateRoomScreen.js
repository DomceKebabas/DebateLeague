import React, { useState, useEffect, useRef } from 'react';
import { Clock, CheckCircle, XCircle, Send, Trophy, Wifi, WifiOff, ArrowLeft, AlertCircle, Crown, Users } from 'lucide-react';
import { useAuth } from '../contexts/AuthContext';
import { api } from '../services/api';
import { signalRService } from '../services/signalRService';
import { useTeam } from '../hooks/useTeam';
import { useTurn } from '../hooks/useTurn';
import { formatTimeRemaining } from '../utils/formatters';
import TeamDisplay from '../components/team/TeamDisplay';
import TurnIndicator from '../components/turn/TurnIndicator';
import TurnOrderDisplay from '../components/turn/TurnOrderDisplay';
import ArgumentInput from '../components/arguments/ArgumentInput';
import EvaluationDisplay from '../components/evaluation/EvaluationDisplay';

export default function DebateRoomScreen({ groupId, onBack, onViewLeaderboard }) {
  const [debate, setDebate] = useState(null);
  const [phase, setPhase] = useState(null);
  const [vote, setVote] = useState(null);
  const [hasVoted, setHasVoted] = useState(false);
  const [debateArguments, setDebateArguments] = useState([]);
  const [messages, setMessages] = useState([]);
  const [newMessage, setNewMessage] = useState('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState(null);
  const [result, setResult] = useState(null);
  const [individualEvaluation, setIndividualEvaluation] = useState(null);
  const [isConnected, setIsConnected] = useState(false);
  const [typingUsers, setTypingUsers] = useState(new Set());
  const [onlineUsers, setOnlineUsers] = useState(new Set());
  
  // NEW: Team creation states
  const [canCreateTeams, setCanCreateTeams] = useState(false);
  const [teamCreationMessage, setTeamCreationMessage] = useState('');
  
  const { user, token } = useAuth();
  const messagesEndRef = useRef(null);
  const typingTimeoutRef = useRef(null);
  const messageHandledRef = useRef(new Set());
  const voteCheckedRef = useRef(null);
  const currentDebateIdRef = useRef(null);
  const debateRef = useRef(null);
  const refreshTeamsRef = useRef(null);

  // Use custom hooks
  const { teams, userTeam, declineLeadership: handleDeclineLeadership, refresh: refreshTeams } = useTeam(debate?.id, user?.id);
  const { currentTurn, turnHistory, isUsersTurn, completeTurn, refresh: refreshTurns } = useTurn(debate?.id, user?.id);

  // Keep refs updated with latest values
  useEffect(() => {
    debateRef.current = debate;
    refreshTeamsRef.current = refreshTeams;
  }, [debate, refreshTeams]);

  // Reset vote check when debate changes
  useEffect(() => {
    if (debate?.id && currentDebateIdRef.current !== debate.id) {
      console.log('Debate changed, resetting vote check');
      currentDebateIdRef.current = debate.id;
      voteCheckedRef.current = null;
      setHasVoted(false);
      setVote(null);
    }
  }, [debate?.id]);

  useEffect(() => {
    initializeRoom();
    return () => {
      cleanupRoom();
    };
  }, [groupId, token]);

  useEffect(() => {
    messagesEndRef.current?.scrollIntoView({ behavior: 'smooth' });
  }, [messages, debateArguments]);

  // NEW: Check if teams can be created (50% threshold)
  useEffect(() => {
    if (debate && hasVoted && phase === 'voting') {
      const checkInterval = setInterval(checkCanCreateTeams, 5000);
      checkCanCreateTeams(); // Check immediately
      return () => clearInterval(checkInterval);
    }
  }, [debate, hasVoted, phase]);

  // NEW: Poll debate status to detect automatic evaluation
  useEffect(() => {
    if (debate && phase === 'debating') {
      const statusInterval = setInterval(async () => {
        try {
          const updated = await api.debates.getById(debate.id);
          if (updated.status === 'Evaluated' || updated.status === 'Closed') {
            clearInterval(statusInterval);
            setPhase('results');
            await loadResult(debate.id);
          }
        } catch (err) {
          console.error('Status poll error:', err);
        }
      }, 10000); // Check every 10 seconds
      
      return () => clearInterval(statusInterval);
    }
  }, [debate, phase]);

  const initializeRoom = async () => {
    try {
      setLoading(true);
      setError(null);

      await loadDebate();
      await loadMessages();

      if (token) {
        await connectToSignalR();
      }
    } catch (err) {
      setError(err.message || 'Failed to initialize room');
      console.error('Failed to initialize room:', err);
    } finally {
      setLoading(false);
    }
  };

  const connectToSignalR = async () => {
    try {
      await signalRService.connect(token);
      
      await new Promise(resolve => setTimeout(resolve, 200));
      
      if (!signalRService.isConnected()) {
        console.error('SignalR not connected after connection attempt');
        setIsConnected(false);
        return;
      }

      await signalRService.joinGroup(groupId);
      setIsConnected(true);

      const unsubscribeMessage = signalRService.onMessage((message) => {
        const messageKey = `${message.userId}-${message.content}-${new Date(message.timestamp || Date.now()).getTime()}`;
        if (messageHandledRef.current.has(messageKey)) {
          return;
        }
        messageHandledRef.current.add(messageKey);
        
        setTimeout(() => {
          messageHandledRef.current.delete(messageKey);
        }, 5000);
        
        setMessages(prev => {
          const exists = prev.some(m => 
            m.userId === message.userId && 
            m.content === message.content &&
            Math.abs(new Date(m.timestamp || m.sentAt) - new Date(message.timestamp || Date.now())) < 1000
          );
          if (exists) return prev;
          return [...prev, message];
        });
      });

      const unsubscribeUserJoined = signalRService.onUserJoined((username) => {
        setOnlineUsers(prev => new Set([...prev, username]));
        setMessages(prev => [...prev, {
          id: Date.now(),
          content: `${username} joined the debate`,
          isSystem: true,
          timestamp: new Date()
        }]);
      });

      const unsubscribeUserLeft = signalRService.onUserLeft((username) => {
        setOnlineUsers(prev => {
          const updated = new Set(prev);
          updated.delete(username);
          return updated;
        });
        setMessages(prev => [...prev, {
          id: Date.now(),
          content: `${username} left the debate`,
          isSystem: true,
          timestamp: new Date()
        }]);
      });

      const unsubscribeNewArgument = signalRService.onNewArgument((debateId, argument) => {
        if (debate && debate.id === debateId) {
          setDebateArguments(prev => {
            const exists = prev.some(a => a.id === argument.id);
            if (exists) return prev;
            return [...prev, argument];
          });
          refreshTurns();
        }
      });

      const unsubscribeNewVote = signalRService.onNewVote((debateId, username, isPro) => {
        setMessages(prev => [...prev, {
          id: Date.now(),
          content: `${username} voted ${isPro ? 'PRO' : 'CON'}`,
          isSystem: true,
          timestamp: new Date()
        }]);

        // Use refs to access latest values (avoid stale closure)
        if (debateRef.current?.id && refreshTeamsRef.current) {
          setTimeout(() => {
            refreshTeamsRef.current();
          }, 1000);
        }
      });

      const unsubscribeTyping = signalRService.onTyping((username, isTyping) => {
        setTypingUsers(prev => {
          const updated = new Set(prev);
          if (isTyping) {
            updated.add(username);
          } else {
            updated.delete(username);
          }
          return updated;
        });
      });

      const unsubscribeResults = signalRService.onDebateResults((debateId, results) => {
        if (debate && debate.id === debateId) {
          setResult(results);
          setPhase('results');
        }
      });

      return () => {
        unsubscribeMessage();
        unsubscribeUserJoined();
        unsubscribeUserLeft();
        unsubscribeNewArgument();
        unsubscribeNewVote();
        unsubscribeTyping();
        unsubscribeResults();
      };
    } catch (err) {
      console.error('SignalR connection failed:', err);
      setIsConnected(false);
    }
  };

  const cleanupRoom = async () => {
    try {
      if (signalRService.isConnected()) {
        await signalRService.leaveGroup(groupId);
      }
    } catch (err) {
      console.error('Cleanup error:', err);
    }
  };

  const loadDebate = async () => {
    const debates = await api.debates.getActive(groupId);

    if (debates.length > 0) {
      const debateData = debates[0];
      setDebate(debateData);
      await loadArguments(debateData.id);

      if (debateData.status === 'Active') {
        if (voteCheckedRef.current !== debateData.id) {
          voteCheckedRef.current = debateData.id;

          try {
            const votes = await api.debates.getVotes(debateData.id);
            const userVote = votes.find(v => v.userId === user.id);

            if (userVote) {
              console.log('User already voted:', userVote);
              setHasVoted(true);
              setVote(userVote.isPro);
            } else {
              console.log('User has not voted yet');
              setHasVoted(false);
              setVote(null);
            }

            // Check if teams exist to determine phase
            try {
              const teams = await api.teams.getDebateTeams(debateData.id);
              if (teams && teams.length > 0) {
                setPhase('debating');
              } else {
                setPhase('voting');
              }
            } catch (err) {
              // Teams don't exist yet - stay in voting phase
              setPhase('voting');
            }
          } catch (err) {
            console.error('Error checking votes:', err);
            voteCheckedRef.current = null;
            setPhase('voting');
          }
        } else {
          // Check teams to determine phase
          try {
            const teams = await api.teams.getDebateTeams(debateData.id);
            if (teams && teams.length > 0) {
              setPhase('debating');
            } else {
              setPhase('voting');
            }
          } catch (err) {
            setPhase('voting');
          }
        }
      } else {
        const endDate = new Date(debateData.endDate);
        const now = new Date();

        if (endDate < now) {
          setPhase('results');
          loadResult(debateData.id);
        } else {
          setPhase('voting');
        }
      }
    }
  };

  const loadArguments = async (debateId) => {
    try {
      const args = await api.debates.getArguments(debateId);
      setDebateArguments(args);
    } catch (err) {
      console.error('Failed to load arguments:', err);
    }
  };

  const loadMessages = async () => {
    try {
      // Load debate-specific messages if debate exists, otherwise load all group messages
      if (debate?.id) {
        const msgs = await api.messages.getByDebate(debate.id);
        setMessages(msgs);
      } else {
        const msgs = await api.messages.getByGroup(groupId);
        setMessages(msgs);
      }
    } catch (err) {
      console.error('Failed to load messages:', err);
    }
  };

  const loadResult = async (debateId) => {
    try {
      const resultData = await api.debates.getResult(debateId);
      setResult(resultData);
      
      if (user) {
        const evalData = await api.evaluation.getIndividualEvaluation(debateId, user.id);
        setIndividualEvaluation(evalData);
      }
    } catch (err) {
      console.error('Failed to load result:', err);
    }
  };

  // NEW: Check if teams can be created
  const checkCanCreateTeams = async () => {
    if (!debate) return;
    try {
      const response = await api.teams.canCreateTeams(debate.id);
      setCanCreateTeams(response.canCreate);
      setTeamCreationMessage(response.message);
    } catch (err) {
      console.error('Failed to check team creation:', err);
    }
  };

  // NEW: Create teams manually
  const handleCreateTeams = async () => {
    if (!debate) return;
    try {
      // Create teams from votes
      await api.teams.createFromVotes(debate.id);

      // Initialize the first turn (PRO leader goes first)
      await api.turns.initializeFirstTurn(debate.id);

      // Refresh teams and turns
      await refreshTeams();
      await refreshTurns();

      setPhase('debating');
    } catch (err) {
      alert('Failed to create teams: ' + err.message);
    }
  };

  const handleVote = async (isPro) => {
    if (!debate || hasVoted) {
      console.log('Vote prevented: already voted or no debate');
      return;
    }
    
    try {
      setHasVoted(true);
      setVote(isPro);
      
      await api.debates.vote(debate.id, isPro);
      
      console.log('Vote successful');
      
      if (signalRService.isConnected()) {
        await signalRService.notifyNewVote(groupId, debate.id, isPro);
      }
      
      // Don't automatically go to debating - let user create teams manually
      // setTimeout(async () => {
      //   setPhase('debating');
      //   await refreshTeams();
      // }, 1000);
    } catch (err) {
      console.error('Vote error:', err);
      
      if (err.message.includes('already voted')) {
        alert('You have already voted for this debate.');
        setPhase('debating');
        await refreshTeams();
      } else {
        alert('Failed to vote: ' + err.message);
        setVote(null);
        setHasVoted(false);
      }
    }
  };

  const handleSubmitArgument = async (content) => {
    if (!debate || !userTeam) return;

    try {
      const argument = await api.arguments.create(
        debate.id,
        content,
        userTeam.isPro,
        false
      );

      setDebateArguments(prev => {
        const exists = prev.some(a => a.id === argument.id);
        if (exists) return prev;
        return [...prev, argument];
      });
      
      await completeTurn();
      
      if (signalRService.isConnected()) {
        await signalRService.notifyNewArgument(groupId, debate.id, argument);
      }

      refreshTeams();
      refreshTurns();
      
      // NEW: Check if debate closed automatically (wait 2 seconds for backend)
      setTimeout(async () => {
        try {
          const updated = await api.debates.getById(debate.id);
          if (updated.status === 'Evaluated' || updated.status === 'Closed') {
            setPhase('results');
            await loadResult(debate.id);
          }
        } catch (err) {
          console.error('Failed to check debate status:', err);
        }
      }, 2000);
      
    } catch (err) {
      // IMPROVED: Better error messages for word limits
      if (err.message.includes('word limit')) {
        alert('❌ Your argument exceeds the word limit! Please shorten it.');
      } else {
        alert('Failed to submit argument: ' + err.message);
      }
    }
  };

  const handleSendMessage = async () => {
    if (!newMessage.trim() || !debate) return;

    try {
      if (signalRService.isConnected()) {
        await signalRService.notifyTyping(groupId, false);
      }

      // Pass debateRoundId to associate message with this specific debate
      await api.messages.create(groupId, newMessage, debate.id);

      setNewMessage('');
    } catch (err) {
      alert('Failed to send message: ' + err.message);
    }
  };

  const handleTyping = () => {
    if (!signalRService.isConnected()) return;

    if (typingTimeoutRef.current) {
      clearTimeout(typingTimeoutRef.current);
    }

    signalRService.notifyTyping(groupId, true);

    typingTimeoutRef.current = setTimeout(() => {
      signalRService.notifyTyping(groupId, false);
    }, 2000);
  };

  // IMPROVED: Leader decline with better validation
  const handleDeclineLeadershipClick = async () => {
    if (!userTeam) return;
    
    // Check if user is the only member
    if (userTeam.members.length === 1) {
      alert('❌ You cannot decline leadership as the only team member.');
      return;
    }
    
    const confirmed = window.confirm(
      'Are you sure you want to decline leadership? It will be passed to the next team member.'
    );
    
    if (confirmed) {
      try {
        const success = await handleDeclineLeadership(userTeam.id);
        if (success) {
          alert('✅ Leadership passed successfully');
          await refreshTeams();
        } else {
          alert('❌ Failed to decline leadership');
        }
      } catch (err) {
        if (err.message.includes('only team member')) {
          alert('❌ Cannot decline: You are the only team member');
        } else {
          alert('❌ Failed to decline leadership: ' + err.message);
        }
      }
    }
  };

  const handleEndDebate = () => {
    setPhase('results');
    if (debate) {
      loadResult(debate.id);
    }
  };

  const userTeamMember = userTeam?.members?.find(m => m.userId === user?.id);
  const userWordLimit = userTeamMember?.wordsAllocated || 250;

  // Chat is enabled once user has voted (for team coordination)
  // Available during all phases after voting
  const canSendMessage = hasVoted;

  if (loading) {
    return (
      <div className="min-h-screen bg-gray-900 flex items-center justify-center">
        <div className="text-center">
          <div className="animate-spin rounded-full h-12 w-12 border-b-2 border-purple-500 mx-auto"></div>
          <p className="mt-4 text-gray-400">Loading debate...</p>
        </div>
      </div>
    );
  }

  if (!debate) {
    return (
      <div className="min-h-screen bg-gray-900 flex items-center justify-center">
        <div className="text-center">
          <Clock className="w-16 h-16 text-gray-600 mx-auto mb-4" />
          <p className="text-gray-400">No active debate. Waiting for next round...</p>
          <button
            onClick={onBack}
            className="mt-4 text-purple-400 hover:text-purple-300"
          >
            Back to Groups
          </button>
        </div>
      </div>
    );
  }

  return (
    <div className="min-h-screen bg-gray-900 flex flex-col">
      {/* Header */}
      <div className="bg-gray-800 shadow-lg border-b border-purple-900">
        <div className="max-w-7xl mx-auto px-4 py-4">
          <button onClick={onBack} className="text-purple-400 hover:text-purple-300 mb-2 flex items-center space-x-2">
            <ArrowLeft className="w-4 h-4" />
            <span>Back to Groups</span>
          </button>
          <div className="flex justify-between items-start">
            <div>
              <h1 className="text-2xl font-bold text-white">{debate.topic}</h1>
              <div className="flex items-center space-x-4 mt-2 text-sm text-gray-400">
                <span className={`px-3 py-1 rounded-full ${
                  phase === 'voting' ? 'bg-blue-900 text-blue-300' :
                  phase === 'debating' ? 'bg-green-900 text-green-300' :
                  'bg-purple-900 text-purple-300'
                }`}>
                  {phase === 'voting' ? 'Voting Phase' : 
                   phase === 'debating' ? 'Debate Phase' : 
                   'Results'}
                </span>
                <Clock className="w-4 h-4" />
                <span>{formatTimeRemaining(debate.endDate)}</span>
                {isConnected ? (
                  <div className="flex items-center space-x-1 text-green-400">
                    <Wifi className="w-4 h-4" />
                    <span>Live</span>
                  </div>
                ) : (
                  <div className="flex items-center space-x-1 text-red-400">
                    <WifiOff className="w-4 h-4" />
                    <span>Offline</span>
                  </div>
                )}
                {onlineUsers.size > 0 && (
                  <span className="text-gray-400">{onlineUsers.size} online</span>
                )}
              </div>
            </div>
          </div>
        </div>
      </div>

      {error && (
        <div className="max-w-7xl mx-auto px-4 py-4">
          <div className="bg-red-900 border border-red-700 text-red-200 px-4 py-3 rounded-lg">
            {error}
          </div>
        </div>
      )}

      {/* Voting Phase */}
      {phase === 'voting' && (
        <div className="flex-1 flex items-center justify-center p-4">
          <div className="max-w-2xl w-full bg-gray-800 rounded-lg shadow-lg p-8 border border-purple-700">
            <h2 className="text-2xl font-bold text-center mb-8 text-white">Cast Your Vote</h2>
            <p className="text-center text-gray-400 mb-6">
              Choose your position on this debate topic. You'll be placed on a team based on your vote.
            </p>
            <div className="grid grid-cols-2 gap-4">
              <button
                onClick={() => handleVote(true)}
                disabled={hasVoted}
                className={`p-8 rounded-lg border-2 transition ${
                  vote === true
                    ? 'border-green-500 bg-green-900'
                    : 'border-gray-600 hover:border-green-500 bg-gray-700'
                } ${hasVoted && vote !== true ? 'opacity-50 cursor-not-allowed' : ''}`}
              >
                <CheckCircle className="w-16 h-16 text-green-500 mx-auto mb-4" />
                <h3 className="text-xl font-bold text-white">PRO</h3>
                <p className="text-gray-400 mt-2">Support the statement</p>
              </button>
              <button
                onClick={() => handleVote(false)}
                disabled={hasVoted}
                className={`p-8 rounded-lg border-2 transition ${
                  vote === false
                    ? 'border-red-500 bg-red-900'
                    : 'border-gray-600 hover:border-red-500 bg-gray-700'
                } ${hasVoted && vote !== false ? 'opacity-50 cursor-not-allowed' : ''}`}
              >
                <XCircle className="w-16 h-16 text-red-500 mx-auto mb-4" />
                <h3 className="text-xl font-bold text-white">CON</h3>
                <p className="text-gray-400 mt-2">Oppose the statement</p>
              </button>
            </div>
            {hasVoted && (
              <div className="mt-6 bg-blue-900 bg-opacity-20 border border-blue-700 rounded-lg p-4 text-center">
                <p className="text-blue-200">
                  Vote recorded! Waiting for other participants...
                </p>
              </div>
            )}

            {/* NEW: Team Creation UI */}
            {hasVoted && (
              <div className="mt-6 bg-gray-800 rounded-lg p-6 border border-purple-700">
                <h3 className="text-xl font-bold text-white mb-4">Team Formation</h3>
                <p className="text-gray-300 mb-4">{teamCreationMessage}</p>
                
                {canCreateTeams ? (
                  <button
                    onClick={handleCreateTeams}
                    className="w-full bg-purple-600 text-white py-3 rounded-lg hover:bg-purple-700 transition font-semibold flex items-center justify-center space-x-2"
                  >
                    <Users className="w-5 h-5" />
                    <span>Start Debate (Create Teams)</span>
                  </button>
                ) : (
                  <div className="text-center">
                    <div className="animate-pulse text-gray-400 mb-2">
                      Waiting for more participants...
                    </div>
                    <p className="text-sm text-gray-500">
                      Need at least 50% of group members to vote
                    </p>
                  </div>
                )}
              </div>
            )}
          </div>
        </div>
      )}

      {/* Debate Phase */}
      {phase === 'debating' && (
        <div className="flex-1 flex flex-col max-w-7xl w-full mx-auto p-4 space-y-4">
          {teams.length > 0 && (
            <div className="grid md:grid-cols-2 gap-4">
              {teams.map(team => (
                <TeamDisplay
                  key={team.id}
                  team={team}
                  isUserTeam={userTeam?.id === team.id}
                />
              ))}
            </div>
          )}

          {userTeamMember?.isLeader && (
            <div className="bg-yellow-900 bg-opacity-20 border border-yellow-700 rounded-lg p-4">
              <div className="flex items-start space-x-3">
                <Crown className="w-5 h-5 text-yellow-400 mt-0.5" />
                <div className="flex-1">
                  <h4 className="font-semibold text-yellow-400 mb-1">You are the Team Leader!</h4>
                  <p className="text-sm text-yellow-200 mb-3">
                    You must present your team's opening statement first.
                  </p>
                  {userTeam.members.length > 1 && (
                    <button 
                      onClick={handleDeclineLeadershipClick}
                      className="bg-yellow-700 text-white px-4 py-2 rounded-lg hover:bg-yellow-600 text-sm"
                    >
                      Decline Leadership (pass to next member)
                    </button>
                  )}
                </div>
              </div>
            </div>
          )}

          {currentTurn && (
            <TurnIndicator
              turn={currentTurn}
              isYourTurn={isUsersTurn}
            />
          )}

          {!isUsersTurn && userTeam && (
            <div className="bg-orange-900 bg-opacity-20 border border-orange-700 rounded-lg p-4">
              <div className="flex items-start space-x-3">
                <AlertCircle className="w-5 h-5 text-orange-400 mt-0.5" />
                <div>
                  <h4 className="font-semibold text-orange-400 mb-1">Not Your Turn</h4>
                  <p className="text-sm text-orange-200">
                    Please wait for {currentTurn?.username} to submit their argument. You cannot send arguments until it's your turn.
                  </p>
                </div>
              </div>
            </div>
          )}

          {turnHistory.length > 0 && (
            <TurnOrderDisplay
              turns={turnHistory}
              currentTurnId={currentTurn?.id}
            />
          )}

          {userTeam && (
            <ArgumentInput
              onSubmit={handleSubmitArgument}
              wordLimit={userWordLimit}
              disabled={!isUsersTurn}
              placeholder={isUsersTurn ? "Present your argument here..." : "Wait for your turn to submit arguments"}
            />
          )}

          <div className="bg-gray-800 rounded-lg shadow-lg flex-1 flex flex-col overflow-hidden border border-gray-700">
            <div className="flex-1 overflow-y-auto p-4 space-y-3">
              {debateArguments.length === 0 && messages.length === 0 ? (
                <div className="text-center py-12">
                  <p className="text-gray-400">No arguments yet. Waiting for the first team leader to present their case.</p>
                </div>
              ) : (
                <>
                  {/* Combine and sort messages and arguments by timestamp */}
                  {[
                    ...debateArguments.map(arg => ({ ...arg, type: 'argument', timestamp: arg.createdAt })),
                    ...messages.map(msg => ({ ...msg, type: 'message', timestamp: msg.sentAt || msg.timestamp }))
                  ]
                    .sort((a, b) => new Date(a.timestamp) - new Date(b.timestamp))
                    .map((item) => {
                      if (item.type === 'argument') {
                        return (
                          <div
                            key={`arg-${item.id}`}
                            className={`flex ${item.username === user.username ? 'justify-end' : 'justify-start'}`}
                          >
                            <div className={`max-w-xs lg:max-w-md px-4 py-2 rounded-lg ${
                              item.username === user.username
                                ? 'bg-purple-600 text-white'
                                : item.isPro
                                ? 'bg-green-900 text-gray-200'
                                : 'bg-red-900 text-gray-200'
                            }`}>
                              <div className="flex items-center space-x-2 mb-1">
                                <span className="font-semibold text-sm">{item.username || 'Anonymous'}</span>
                                <span className={`text-xs px-2 py-0.5 rounded ${
                                  item.isPro ? 'bg-green-700 text-green-200' : 'bg-red-700 text-red-200'
                                }`}>
                                  {item.isPro ? 'PRO' : 'CON'}
                                </span>
                                {item.isAI && (
                                  <span className="text-xs px-2 py-0.5 rounded bg-blue-700 text-blue-200">
                                    AI
                                  </span>
                                )}
                              </div>
                              <p className="text-sm whitespace-pre-wrap">{item.content}</p>
                            </div>
                          </div>
                        );
                      } else {
                        // Message
                        return (
                          <div
                            key={`msg-${item.id}`}
                            className={`flex ${item.isSystem ? 'justify-center' : item.userId === user.id ? 'justify-end' : 'justify-start'}`}
                          >
                            {item.isSystem ? (
                              <div className="text-xs text-gray-500 italic">{item.content}</div>
                            ) : (
                              <div className={`max-w-xs lg:max-w-md px-4 py-2 rounded-lg ${
                                item.userId === user.id
                                  ? 'bg-blue-600 text-white'
                                  : 'bg-gray-700 text-gray-200'
                              }`}>
                                <div className="flex items-center space-x-2 mb-1">
                                  <span className="font-semibold text-sm">{item.username || 'Anonymous'}</span>
                                  <span className="text-xs text-gray-400">
                                    {new Date(item.sentAt || item.timestamp).toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' })}
                                  </span>
                                </div>
                                <p className="text-sm">{item.content}</p>
                              </div>
                            )}
                          </div>
                        );
                      }
                    })}
                </>
              )}
              <div ref={messagesEndRef} />
            </div>

            {typingUsers.size > 0 && (
              <div className="px-4 py-2 text-xs text-gray-400 italic">
                {Array.from(typingUsers).join(', ')} {typingUsers.size === 1 ? 'is' : 'are'} typing...
              </div>
            )}

            <div className="border-t border-gray-700 p-4">
              {/* CHANGED: New chat permission message */}
              {!canSendMessage && phase === 'debating' && (
                <div className="mb-2 text-sm text-orange-400 flex items-center space-x-2">
                  <AlertCircle className="w-4 h-4" />
                  <span>Vote first to participate in the debate chat</span>
                </div>
              )}
              <div className="flex space-x-2">
                <input
                  type="text"
                  value={newMessage}
                  onChange={(e) => {
                    setNewMessage(e.target.value);
                    if (canSendMessage) {
                      handleTyping();
                    }
                  }}
                  onKeyPress={(e) => e.key === 'Enter' && canSendMessage && handleSendMessage()}
                  placeholder={canSendMessage ? "Send a message..." : "Vote first to participate in chat"}
                  disabled={!canSendMessage}
                  className="flex-1 px-4 py-2 bg-gray-700 border border-gray-600 rounded-lg focus:ring-2 focus:ring-purple-500 focus:border-transparent text-white disabled:opacity-50 disabled:cursor-not-allowed"
                />
                <button
                  onClick={handleSendMessage}
                  disabled={!canSendMessage}
                  className="bg-purple-600 text-white px-6 py-2 rounded-lg hover:bg-purple-700 transition flex items-center space-x-2 disabled:opacity-50 disabled:cursor-not-allowed"
                >
                  <Send className="w-5 h-5" />
                </button>
              </div>
            </div>
          </div>
        </div>
      )}

      {/* Results Phase */}
      {phase === 'results' && (
        <div className="flex-1 flex items-center justify-center p-4">
          <div className="max-w-4xl w-full">
            <EvaluationDisplay
              result={result}
              individualEvaluation={individualEvaluation}
            />
            <button
              onClick={onBack}
              className="w-full mt-6 bg-purple-600 text-white py-3 rounded-lg hover:bg-purple-700 transition font-semibold"
            >
              Back to Groups
            </button>
          </div>
        </div>
      )}
    </div>
  );
}