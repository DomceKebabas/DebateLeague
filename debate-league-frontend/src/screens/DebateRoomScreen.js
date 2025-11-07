import React, { useState, useEffect, useRef } from 'react';
import { Clock, CheckCircle, XCircle, Send, Trophy, Wifi, WifiOff } from 'lucide-react';
import { useAuth } from '../contexts/AuthContext';
import { api } from '../services/api';
import { signalRService } from '../services/signalRService';

const formatTimeRemaining = (endDate) => {
  const now = new Date();
  const end = new Date(endDate);
  const ms = end - now;
  
  if (ms <= 0) return 'Ended';
  
  const hours = Math.floor(ms / 3600000);
  const minutes = Math.floor((ms % 3600000) / 60000);
  
  if (hours > 0) {
    return `${hours}h ${minutes}m remaining`;
  }
  return `${minutes}m remaining`;
};

export default function DebateRoomScreen({ groupId, onBack }) {
  const [debate, setDebate] = useState(null);
  const [phase, setPhase] = useState('voting');
  const [vote, setVote] = useState(null);
  const [debateArguments, setDebateArguments] = useState([]);
  const [messages, setMessages] = useState([]);
  const [newMessage, setNewMessage] = useState('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState(null);
  const [result, setResult] = useState(null);
  const [isConnected, setIsConnected] = useState(false);
  const [typingUsers, setTypingUsers] = useState(new Set());
  const [onlineUsers, setOnlineUsers] = useState(new Set());
  const { user, token } = useAuth();
  const messagesEndRef = useRef(null);
  const typingTimeoutRef = useRef(null);

  useEffect(() => {
    initializeRoom();
    return () => {
      cleanupRoom();
    };
  }, [groupId, token]);

  useEffect(() => {
    messagesEndRef.current?.scrollIntoView({ behavior: 'smooth' });
  }, [messages, debateArguments]);

  const initializeRoom = async () => {
    try {
      setLoading(true);
      setError(null);

      // Load debate data
      await loadDebate();
      await loadMessages();

      // Connect to SignalR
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
      
      // Wait for connection to be fully established
      await new Promise(resolve => setTimeout(resolve, 200));
      
      if (!signalRService.isConnected()) {
        console.error('SignalR not connected after connection attempt');
        setIsConnected(false);
        return;
      }

      await signalRService.joinGroup(groupId);
      setIsConnected(true);

      // Set up event listeners
      const unsubscribeMessage = signalRService.onMessage((message) => {
        setMessages(prev => [...prev, message]);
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
          setDebateArguments(prev => [...prev, argument]);
        }
      });

      const unsubscribeNewVote = signalRService.onNewVote((debateId, username, isPro) => {
        setMessages(prev => [...prev, {
          id: Date.now(),
          content: `${username} voted ${isPro ? 'PRO' : 'CON'}`,
          isSystem: true,
          timestamp: new Date()
        }]);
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

      // Store cleanup functions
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
      
      // Check if debate has ended
      const endDate = new Date(debateData.endDate);
      const now = new Date();
      
      console.log('Debate timing:', {
        now: now.toISOString(),
        endDate: endDate.toISOString(),
        hasEnded: endDate < now
      });
      
      if (endDate < now) {
        setPhase('results');
        loadResult(debateData.id);
      } else {
        // For testing, start directly in debating phase
        setPhase('debating');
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
      const msgs = await api.messages.getByGroup(groupId);
      setMessages(msgs);
    } catch (err) {
      console.error('Failed to load messages:', err);
    }
  };

  const loadResult = async (debateId) => {
    try {
      const resultData = await api.debates.getResult(debateId);
      setResult(resultData);
    } catch (err) {
      console.error('Failed to load result:', err);
    }
  };

  const handleVote = async (isPro) => {
    if (!debate) return;
    
    try {
      setVote(isPro);
      await api.debates.vote(debate.id, isPro);
      
      // Notify via SignalR
      if (signalRService.isConnected()) {
        await signalRService.notifyNewVote(groupId, debate.id, isPro);
      }
      
      setTimeout(() => setPhase('debating'), 1000);
    } catch (err) {
      alert('Failed to vote: ' + err.message);
      setVote(null);
    }
  };

  const handleSendMessage = async () => {
    if (!newMessage.trim() || !debate) return;

    try {
      // Stop typing indicator
      if (signalRService.isConnected()) {
        await signalRService.notifyTyping(groupId, false);
      }

      // Send via SignalR for instant delivery
      if (signalRService.isConnected()) {
        await signalRService.sendMessage(groupId, newMessage);
      }

      // Also save to database
      await api.messages.create(groupId, newMessage);
      
      setNewMessage('');
    } catch (err) {
      alert('Failed to send message: ' + err.message);
    }
  };

  const handleTyping = () => {
    if (!signalRService.isConnected()) return;

    // Clear existing timeout
    if (typingTimeoutRef.current) {
      clearTimeout(typingTimeoutRef.current);
    }

    // Send typing indicator
    signalRService.notifyTyping(groupId, true);

    // Set timeout to stop typing indicator
    typingTimeoutRef.current = setTimeout(() => {
      signalRService.notifyTyping(groupId, false);
    }, 2000);
  };

  const handleEndDebate = () => {
    setPhase('results');
    if (debate) {
      loadResult(debate.id);
    }
  };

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
          <button onClick={onBack} className="text-purple-400 hover:text-purple-300 mb-2">
            ← Back to Groups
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
            <div className="grid grid-cols-2 gap-4">
              <button
                onClick={() => handleVote(true)}
                disabled={vote !== null}
                className={`p-8 rounded-lg border-2 transition ${
                  vote === true
                    ? 'border-green-500 bg-green-900'
                    : 'border-gray-600 hover:border-green-500 bg-gray-700'
                } ${vote !== null && vote !== true ? 'opacity-50 cursor-not-allowed' : ''}`}
              >
                <CheckCircle className="w-16 h-16 text-green-500 mx-auto mb-4" />
                <h3 className="text-xl font-bold text-white">PRO</h3>
                <p className="text-gray-400 mt-2">Support the statement</p>
              </button>
              <button
                onClick={() => handleVote(false)}
                disabled={vote !== null}
                className={`p-8 rounded-lg border-2 transition ${
                  vote === false
                    ? 'border-red-500 bg-red-900'
                    : 'border-gray-600 hover:border-red-500 bg-gray-700'
                } ${vote !== null && vote !== false ? 'opacity-50 cursor-not-allowed' : ''}`}
              >
                <XCircle className="w-16 h-16 text-red-500 mx-auto mb-4" />
                <h3 className="text-xl font-bold text-white">CON</h3>
                <p className="text-gray-400 mt-2">Oppose the statement</p>
              </button>
            </div>
          </div>
        </div>
      )}

      {/* Debate Phase */}
      {phase === 'debating' && (
        <div className="flex-1 flex flex-col max-w-7xl w-full mx-auto p-4">
          <div className="bg-gray-800 rounded-lg shadow-lg flex-1 flex flex-col overflow-hidden border border-gray-700">
            <div className="flex-1 overflow-y-auto p-4 space-y-3">
              {messages.length === 0 && debateArguments.length === 0 ? (
                <div className="text-center py-12">
                  <p className="text-gray-400">No messages yet. Be the first to share your thoughts!</p>
                </div>
              ) : (
                <>
                  {messages.map((msg) => msg.isSystem ? (
                    <div key={msg.id} className="text-center">
                      <span className="text-xs text-gray-500 italic">{msg.content}</span>
                    </div>
                  ) : (
                    <div
                      key={msg.id}
                      className={`flex ${msg.username === user.username ? 'justify-end' : 'justify-start'}`}
                    >
                      <div className={`max-w-xs lg:max-w-md px-4 py-2 rounded-lg ${
                        msg.username === user.username
                          ? 'bg-purple-600 text-white'
                          : 'bg-gray-700 text-gray-200'
                      }`}>
                        <div className="flex items-center space-x-2 mb-1">
                          <span className="font-semibold text-sm">{msg.username || 'Anonymous'}</span>
                        </div>
                        <p className="text-sm">{msg.content}</p>
                      </div>
                    </div>
                  ))}
                  
                  {debateArguments.map((arg) => (
                    <div
                      key={arg.id}
                      className={`flex ${arg.username === user.username ? 'justify-end' : 'justify-start'}`}
                    >
                      <div className={`max-w-xs lg:max-w-md px-4 py-2 rounded-lg ${
                        arg.username === user.username
                          ? 'bg-purple-600 text-white'
                          : arg.isPro
                          ? 'bg-green-900 text-gray-200'
                          : 'bg-red-900 text-gray-200'
                      }`}>
                        <div className="flex items-center space-x-2 mb-1">
                          <span className="font-semibold text-sm">{arg.username || 'Anonymous'}</span>
                          <span className={`text-xs px-2 py-0.5 rounded ${
                            arg.isPro ? 'bg-green-700 text-green-200' : 'bg-red-700 text-red-200'
                          }`}>
                            {arg.isPro ? 'PRO' : 'CON'}
                          </span>
                          {arg.isAI && (
                            <span className="text-xs px-2 py-0.5 rounded bg-blue-700 text-blue-200">
                              AI
                            </span>
                          )}
                        </div>
                        <p className="text-sm">{arg.content}</p>
                      </div>
                    </div>
                  ))}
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
              <div className="flex space-x-2">
                <input
                  type="text"
                  value={newMessage}
                  onChange={(e) => {
                    setNewMessage(e.target.value);
                    handleTyping();
                  }}
                  onKeyPress={(e) => e.key === 'Enter' && handleSendMessage()}
                  placeholder="Share your thoughts..."
                  className="flex-1 px-4 py-2 bg-gray-700 border border-gray-600 rounded-lg focus:ring-2 focus:ring-purple-500 focus:border-transparent text-white"
                />
                <button
                  onClick={handleSendMessage}
                  className="bg-purple-600 text-white px-6 py-2 rounded-lg hover:bg-purple-700 transition flex items-center space-x-2"
                >
                  <Send className="w-5 h-5" />
                  <span>Send</span>
                </button>
              </div>
            </div>
          </div>

          <button
            onClick={handleEndDebate}
            className="mt-4 bg-red-600 text-white px-6 py-2 rounded-lg hover:bg-red-700 transition"
          >
            View Results
          </button>
        </div>
      )}

      {/* Results Phase */}
      {phase === 'results' && (
        <div className="flex-1 flex items-center justify-center p-4">
          <div className="max-w-2xl w-full bg-gray-800 rounded-lg shadow-lg p-8 border border-purple-700">
            <Trophy className="w-16 h-16 text-yellow-500 mx-auto mb-4" />
            <h2 className="text-3xl font-bold text-center mb-8 text-white">Debate Results</h2>
            
            {result ? (
              <>
                <div className="grid grid-cols-2 gap-4 mb-8">
                  <div className="text-center p-6 bg-green-900 rounded-lg border border-green-700">
                    <h3 className="text-lg font-bold text-gray-200 mb-2">PRO Side</h3>
                    <p className="text-4xl font-bold text-green-400">{result.proScore}</p>
                    <p className="text-sm text-gray-400 mt-2">Points</p>
                  </div>
                  <div className="text-center p-6 bg-red-900 rounded-lg border border-red-700">
                    <h3 className="text-lg font-bold text-gray-200 mb-2">CON Side</h3>
                    <p className="text-4xl font-bold text-red-400">{result.conScore}</p>
                    <p className="text-sm text-gray-400 mt-2">Points</p>
                  </div>
                </div>

                <div className="bg-gray-700 p-6 rounded-lg mb-6 border border-gray-600">
                  <h3 className="font-bold text-white mb-2">AI Summary</h3>
                  <p className="text-gray-300 text-sm leading-relaxed">
                    {result.summary}
                  </p>
                </div>

                <div className="text-center mb-6">
                  <div className={`inline-flex items-center space-x-2 px-6 py-3 rounded-full border ${
                    result.proScore > result.conScore
                      ? 'bg-green-900 text-green-300 border-green-700'
                      : result.conScore > result.proScore
                      ? 'bg-red-900 text-red-300 border-red-700'
                      : 'bg-gray-700 text-gray-300 border-gray-600'
                  }`}>
                    <Trophy className="w-5 h-5" />
                    <span className="font-bold">
                      {result.proScore > result.conScore
                        ? 'PRO Side Wins!'
                        : result.conScore > result.proScore
                        ? 'CON Side Wins!'
                        : "It's a Tie!"}
                    </span>
                  </div>
                </div>
              </>
            ) : (
              <div className="text-center py-12">
                <p className="text-gray-400">Results not available yet. Check back later!</p>
              </div>
            )}

            <button
              onClick={onBack}
              className="w-full bg-purple-600 text-white py-2 rounded-lg hover:bg-purple-700 transition"
            >
              Back to Groups
            </button>
          </div>
        </div>
      )}
    </div>
  );
}