import React, { useState, useEffect, useRef } from 'react';
import { User, Users, MessageCircle, Trophy, LogOut, Send, Clock, CheckCircle, XCircle, Star, TrendingUp } from 'lucide-react';

// Mock API Service - Replace with real API calls to http://localhost:5024/api
const API_BASE = 'http://localhost:5024/api';

const api = {
  auth: {
    login: async (email, password) => {
      return { user: { id: '1', username: 'TestUser', email, totalScore: 1250 }, token: 'mock-token' };
    },
    register: async (username, email, password) => {
      return { user: { id: '1', username, email, totalScore: 0 }, token: 'mock-token' };
    },
    getCurrentUser: async (token) => {
      return { id: '1', username: 'TestUser', email: 'test@test.com', totalScore: 1250 };
    }
  },
  groups: {
    getUserGroups: async () => {
      return [
        { 
          id: 1, 
          name: 'Philosophy Circle', 
          memberCount: 5,
          currentQuestion: 'Is free will an illusion?',
          timeRemaining: 18000000, // 5 hours in ms
          hasVoted: false,
          debateActive: true
        },
        { 
          id: 2, 
          name: 'Tech Ethics Squad', 
          memberCount: 8,
          currentQuestion: 'Should social media be regulated like tobacco?',
          timeRemaining: 43200000, // 12 hours in ms
          hasVoted: true,
          debateActive: true
        },
        { 
          id: 3, 
          name: 'Weekend Warriors', 
          memberCount: 4,
          currentQuestion: null,
          timeRemaining: 0,
          hasVoted: false,
          debateActive: false
        }
      ];
    },
    create: async (name, ownerId) => {
      return { 
        id: Date.now(), 
        name, 
        memberCount: 1, 
        currentQuestion: null,
        timeRemaining: 0,
        hasVoted: false,
        debateActive: false
      };
    },
    getLeaderboard: async (groupId) => {
      return [
        { username: 'Alice', score: 450, rank: 1, debatesWon: 12 },
        { username: 'TestUser', score: 380, rank: 2, debatesWon: 10 },
        { username: 'Bob', score: 320, rank: 3, debatesWon: 8 },
        { username: 'Carol', score: 290, rank: 4, debatesWon: 7 },
        { username: 'Dave', score: 210, rank: 5, debatesWon: 5 }
      ];
    }
  },
  debates: {
    getActive: async (groupId) => {
      return {
        id: 1,
        topic: 'Is free will an illusion?',
        startDate: new Date(Date.now() - 21600000), // Started 6 hours ago
        endDate: new Date(Date.now() + 64800000), // Ends in 18 hours
        status: 'Active',
        groupId: 1,
        userVote: null
      };
    },
    submitVote: async (debateId, isPro) => {
      return { success: true };
    }
  }
};

// Auth Context
const AuthContext = React.createContext(null);

const AuthProvider = ({ children }) => {
  const [user, setUser] = useState(null);
  const [token, setToken] = useState(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    // Simulate checking stored auth
    setTimeout(() => {
      setLoading(false);
    }, 500);
  }, []);

  const login = async (email, password) => {
    const { user, token } = await api.auth.login(email, password);
    setUser(user);
    setToken(token);
  };

  const register = async (username, email, password) => {
    const { user, token } = await api.auth.register(username, email, password);
    setUser(user);
    setToken(token);
  };

  const logout = () => {
    setUser(null);
    setToken(null);
  };

  return (
    <AuthContext.Provider value={{ user, token, login, register, logout, loading }}>
      {children}
    </AuthContext.Provider>
  );
};

const useAuth = () => React.useContext(AuthContext);

// Helper function to format time remaining
const formatTimeRemaining = (ms) => {
  const hours = Math.floor(ms / 3600000);
  const minutes = Math.floor((ms % 3600000) / 60000);
  
  if (hours > 0) {
    return `${hours}h ${minutes}m remaining`;
  }
  return `${minutes}m remaining`;
};

// Login Screen
const LoginScreen = ({ onNavigate }) => {
  const [isLogin, setIsLogin] = useState(true);
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [username, setUsername] = useState('');
  const { login, register } = useAuth();

  const handleSubmit = async () => {
    try {
      if (isLogin) {
        await login(email, password);
      } else {
        await register(username, email, password);
      }
      onNavigate('groups');
    } catch (err) {
      alert('Authentication failed');
    }
  };

  return (
    <div className="min-h-screen bg-gradient-to-br from-purple-900 via-gray-900 to-gray-900 flex items-center justify-center p-4">
      <div className="bg-gray-800 rounded-lg shadow-2xl p-8 w-full max-w-md border border-purple-700">
        <div className="text-center mb-8">
          <MessageCircle className="w-16 h-16 text-purple-500 mx-auto mb-4" />
          <h1 className="text-3xl font-bold text-white">Debate League</h1>
          <p className="text-gray-400 mt-2">Challenge your friends daily</p>
        </div>

        <div className="space-y-4">
          {!isLogin && (
            <div>
              <label className="block text-sm font-medium text-gray-300 mb-2">Username</label>
              <input
                type="text"
                value={username}
                onChange={(e) => setUsername(e.target.value)}
                className="w-full px-4 py-2 bg-gray-700 border border-gray-600 rounded-lg focus:ring-2 focus:ring-purple-500 focus:border-transparent text-white"
              />
            </div>
          )}
          
          <div>
            <label className="block text-sm font-medium text-gray-300 mb-2">Email</label>
            <input
              type="email"
              value={email}
              onChange={(e) => setEmail(e.target.value)}
              className="w-full px-4 py-2 bg-gray-700 border border-gray-600 rounded-lg focus:ring-2 focus:ring-purple-500 focus:border-transparent text-white"
            />
          </div>

          <div>
            <label className="block text-sm font-medium text-gray-300 mb-2">Password</label>
            <input
              type="password"
              value={password}
              onChange={(e) => setPassword(e.target.value)}
              onKeyPress={(e) => e.key === 'Enter' && handleSubmit()}
              className="w-full px-4 py-2 bg-gray-700 border border-gray-600 rounded-lg focus:ring-2 focus:ring-purple-500 focus:border-transparent text-white"
            />
          </div>

          <button
            onClick={handleSubmit}
            className="w-full bg-purple-600 text-white py-2 rounded-lg hover:bg-purple-700 transition font-medium"
          >
            {isLogin ? 'Login' : 'Register'}
          </button>
        </div>

        <div className="mt-4 text-center">
          <button
            onClick={() => setIsLogin(!isLogin)}
            className="text-purple-400 hover:text-purple-300 text-sm"
          >
            {isLogin ? "Don't have an account? Register" : 'Already have an account? Login'}
          </button>
        </div>
      </div>
    </div>
  );
};

// Groups List Screen
const GroupsScreen = ({ onNavigate, onSelectGroup }) => {
  const [groups, setGroups] = useState([]);
  const [showCreate, setShowCreate] = useState(false);
  const [newGroupName, setNewGroupName] = useState('');
  const { user, logout } = useAuth();

  useEffect(() => {
    api.groups.getUserGroups().then(setGroups);
  }, []);

  const handleCreateGroup = async () => {
    if (!newGroupName.trim()) return;
    const group = await api.groups.create(newGroupName, user.id);
    setGroups([...groups, group]);
    setNewGroupName('');
    setShowCreate(false);
  };

  const handleJoinGroup = (groupId) => {
    onSelectGroup(groupId);
    onNavigate('debate');
  };

  return (
    <div className="min-h-screen bg-gray-900">
      {/* Header */}
      <div className="bg-gray-800 shadow-lg border-b border-purple-900">
        <div className="max-w-7xl mx-auto px-4 py-4 flex justify-between items-center">
          <div className="flex items-center space-x-3">
            <MessageCircle className="w-8 h-8 text-purple-500" />
            <h1 className="text-2xl font-bold text-white">Debate League</h1>
          </div>
          <div className="flex items-center space-x-6">
            <div className="flex items-center space-x-2 bg-gray-700 px-4 py-2 rounded-lg">
              <Star className="w-5 h-5 text-yellow-500" />
              <span className="text-white font-semibold">{user?.totalScore}</span>
              <span className="text-gray-400 text-sm">points</span>
            </div>
            <div className="flex items-center space-x-2">
              <User className="w-5 h-5 text-purple-400" />
              <span className="text-gray-300">{user?.username}</span>
            </div>
            <button
              onClick={logout}
              className="flex items-center space-x-2 text-red-400 hover:text-red-300"
            >
              <LogOut className="w-5 h-5" />
              <span>Logout</span>
            </button>
          </div>
        </div>
      </div>

      {/* Content */}
      <div className="max-w-7xl mx-auto px-4 py-8">
        <div className="flex justify-between items-center mb-6">
          <h2 className="text-2xl font-bold text-white">Your Groups</h2>
          <button
            onClick={() => setShowCreate(true)}
            className="bg-purple-600 text-white px-4 py-2 rounded-lg hover:bg-purple-700 transition"
          >
            Create Group
          </button>
        </div>

        {/* Create Group Modal */}
        {showCreate && (
          <div className="fixed inset-0 bg-black bg-opacity-70 flex items-center justify-center p-4 z-50">
            <div className="bg-gray-800 rounded-lg p-6 w-full max-w-md border border-purple-700">
              <h3 className="text-xl font-bold mb-4 text-white">Create New Group</h3>
              <input
                type="text"
                value={newGroupName}
                onChange={(e) => setNewGroupName(e.target.value)}
                onKeyPress={(e) => e.key === 'Enter' && handleCreateGroup()}
                placeholder="Group name"
                className="w-full px-4 py-2 bg-gray-700 border border-gray-600 rounded-lg mb-4 text-white"
              />
              <div className="flex space-x-2">
                <button
                  onClick={handleCreateGroup}
                  className="flex-1 bg-purple-600 text-white py-2 rounded-lg hover:bg-purple-700"
                >
                  Create
                </button>
                <button
                  onClick={() => setShowCreate(false)}
                  className="flex-1 bg-gray-700 text-gray-300 py-2 rounded-lg hover:bg-gray-600"
                >
                  Cancel
                </button>
              </div>
            </div>
          </div>
        )}

        {/* Groups Grid */}
        <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6">
          {groups.map((group) => (
            <div key={group.id} className="bg-gray-800 rounded-lg shadow-lg p-6 hover:shadow-xl transition border border-gray-700">
              <div className="flex items-start justify-between mb-4">
                <div className="flex items-center space-x-3">
                  <Users className="w-10 h-10 text-purple-500" />
                  <div>
                    <h3 className="font-bold text-lg text-white">{group.name}</h3>
                    <p className="text-sm text-gray-400">{group.memberCount} members</p>
                  </div>
                </div>
              </div>
              
              {group.debateActive ? (
                <div className="bg-gray-700 rounded-lg p-4 mb-4">
                  <div className="flex items-center space-x-2 mb-2">
                    <Clock className="w-4 h-4 text-purple-400" />
                    <span className="text-xs text-purple-400">
                      {formatTimeRemaining(group.timeRemaining)}
                    </span>
                  </div>
                  <p className="text-sm text-gray-300 font-medium mb-2">Today's Question:</p>
                  <p className="text-white text-sm">{group.currentQuestion}</p>
                  {group.hasVoted && (
                    <div className="mt-2 flex items-center space-x-1">
                      <CheckCircle className="w-4 h-4 text-green-500" />
                      <span className="text-xs text-green-400">Voted</span>
                    </div>
                  )}
                </div>
              ) : (
                <div className="bg-gray-700 rounded-lg p-4 mb-4">
                  <p className="text-sm text-gray-400">Waiting for today's question...</p>
                </div>
              )}
              
              <button
                onClick={() => handleJoinGroup(group.id)}
                disabled={!group.debateActive}
                className={`w-full py-2 rounded-lg transition text-sm font-medium ${
                  group.debateActive
                    ? 'bg-purple-600 text-white hover:bg-purple-700'
                    : 'bg-gray-700 text-gray-500 cursor-not-allowed'
                }`}
              >
                {group.debateActive ? 'Join Debate' : 'No Active Debate'}
              </button>
            </div>
          ))}
        </div>
      </div>
    </div>
  );
};

// Debate Room Screen
const DebateRoomScreen = ({ groupId, onBack }) => {
  const [debate, setDebate] = useState(null);
  const [phase, setPhase] = useState('voting'); // voting, debating, results
  const [vote, setVote] = useState(null);
  const [messages, setMessages] = useState([]);
  const [newMessage, setNewMessage] = useState('');
  const [showLeaderboard, setShowLeaderboard] = useState(false);
  const [leaderboard, setLeaderboard] = useState([]);
  const [personalScore, setPersonalScore] = useState(0);
  const { user } = useAuth();
  const messagesEndRef = useRef(null);

  useEffect(() => {
    api.debates.getActive(groupId).then(setDebate);
    api.groups.getLeaderboard(groupId).then(setLeaderboard);
  }, [groupId]);

  useEffect(() => {
    messagesEndRef.current?.scrollIntoView({ behavior: 'smooth' });
  }, [messages]);

  const handleVote = async (isPro) => {
    setVote(isPro);
    await api.debates.submitVote(debate.id, isPro);
    setTimeout(() => setPhase('debating'), 1000);
  };

  const handleSendMessage = () => {
    if (!newMessage.trim()) return;

    const message = {
      id: Date.now(),
      content: newMessage,
      username: user.username,
      timestamp: new Date(),
      isPro: vote
    };
    
    setMessages([...messages, message]);
    setNewMessage('');
  };

  const handleEndDebate = () => {
    // Simulate AI scoring
    setPersonalScore(Math.floor(Math.random() * 50) + 50);
    setPhase('results');
  };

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
                <span>18 hours remaining</span>
              </div>
            </div>
            <button
              onClick={() => setShowLeaderboard(!showLeaderboard)}
              className="flex items-center space-x-2 bg-purple-600 text-white px-4 py-2 rounded-lg hover:bg-purple-700"
            >
              <Trophy className="w-5 h-5" />
              <span>Leaderboard</span>
            </button>
          </div>
        </div>
      </div>

      {/* Leaderboard Modal */}
      {showLeaderboard && (
        <div className="fixed inset-0 bg-black bg-opacity-70 flex items-center justify-center p-4 z-50">
          <div className="bg-gray-800 rounded-lg p-6 w-full max-w-md border border-purple-700">
            <h3 className="text-xl font-bold mb-4 text-white flex items-center space-x-2">
              <Trophy className="w-6 h-6 text-yellow-500" />
              <span>Group Leaderboard</span>
            </h3>
            <div className="space-y-2 mb-4">
              {leaderboard.map((entry, index) => (
                <div
                  key={index}
                  className={`flex items-center justify-between p-3 rounded-lg ${
                    entry.username === user.username ? 'bg-purple-900' : 'bg-gray-700'
                  }`}
                >
                  <div className="flex items-center space-x-3">
                    <span className={`font-bold text-lg ${
                      entry.rank === 1 ? 'text-yellow-500' :
                      entry.rank === 2 ? 'text-gray-400' :
                      entry.rank === 3 ? 'text-orange-600' :
                      'text-gray-500'
                    }`}>
                      #{entry.rank}
                    </span>
                    <div>
                      <p className="text-white font-medium">{entry.username}</p>
                      <p className="text-xs text-gray-400">{entry.debatesWon} debates won</p>
                    </div>
                  </div>
                  <div className="flex items-center space-x-2">
                    <Star className="w-4 h-4 text-yellow-500" />
                    <span className="text-white font-bold">{entry.score}</span>
                  </div>
                </div>
              ))}
            </div>
            <button
              onClick={() => setShowLeaderboard(false)}
              className="w-full bg-gray-700 text-gray-300 py-2 rounded-lg hover:bg-gray-600"
            >
              Close
            </button>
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
                className={`p-8 rounded-lg border-2 transition ${
                  vote === true
                    ? 'border-green-500 bg-green-900'
                    : 'border-gray-600 hover:border-green-500 bg-gray-700'
                }`}
              >
                <CheckCircle className="w-16 h-16 text-green-500 mx-auto mb-4" />
                <h3 className="text-xl font-bold text-white">PRO</h3>
                <p className="text-gray-400 mt-2">Support the statement</p>
              </button>
              <button
                onClick={() => handleVote(false)}
                className={`p-8 rounded-lg border-2 transition ${
                  vote === false
                    ? 'border-red-500 bg-red-900'
                    : 'border-gray-600 hover:border-red-500 bg-gray-700'
                }`}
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
              {messages.map((msg) => (
                <div
                  key={msg.id}
                  className={`flex ${msg.username === user.username ? 'justify-end' : 'justify-start'}`}
                >
                  <div className={`max-w-xs lg:max-w-md px-4 py-2 rounded-lg ${
                    msg.username === user.username
                      ? 'bg-purple-600 text-white'
                      : msg.isPro
                      ? 'bg-green-900 text-gray-200'
                      : 'bg-red-900 text-gray-200'
                  }`}>
                    <div className="flex items-center space-x-2 mb-1">
                      <span className="font-semibold text-sm">{msg.username}</span>
                      {msg.isPro !== undefined && (
                        <span className={`text-xs px-2 py-0.5 rounded ${
                          msg.isPro ? 'bg-green-700 text-green-200' : 'bg-red-700 text-red-200'
                        }`}>
                          {msg.isPro ? 'PRO' : 'CON'}
                        </span>
                      )}
                    </div>
                    <p className="text-sm">{msg.content}</p>
                  </div>
                </div>
              ))}
              <div ref={messagesEndRef} />
            </div>

            <div className="border-t border-gray-700 p-4">
              <div className="flex space-x-2">
                <input
                  type="text"
                  value={newMessage}
                  onChange={(e) => setNewMessage(e.target.value)}
                  onKeyPress={(e) => e.key === 'Enter' && handleSendMessage()}
                  placeholder="Share your argument..."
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
            End Debate Early & Get AI Evaluation
          </button>
        </div>
      )}

      {/* Results Phase */}
      {phase === 'results' && (
        <div className="flex-1 flex items-center justify-center p-4">
          <div className="max-w-2xl w-full bg-gray-800 rounded-lg shadow-lg p-8 border border-purple-700">
            <Trophy className="w-16 h-16 text-yellow-500 mx-auto mb-4" />
            <h2 className="text-3xl font-bold text-center mb-8 text-white">Debate Results</h2>
            
            {/* Personal Score */}
            <div className="bg-purple-900 rounded-lg p-6 mb-6 border border-purple-700">
              <div className="flex items-center justify-between mb-2">
                <h3 className="text-lg font-bold text-white">Your Performance</h3>
                <div className="flex items-center space-x-2">
                  <TrendingUp className="w-5 h-5 text-green-400" />
                  <span className="text-green-400 font-bold">+{personalScore}</span>
                </div>
              </div>
              <div className="flex items-center space-x-2">
                <Star className="w-5 h-5 text-yellow-500" />
                <span className="text-white font-semibold text-2xl">{personalScore}</span>
                <span className="text-gray-400">points earned</span>
              </div>
            </div>

            <div className="grid grid-cols-2 gap-4 mb-8">
              <div className="text-center p-6 bg-green-900 rounded-lg border border-green-700">
                <h3 className="text-lg font-bold text-gray-200 mb-2">PRO Side</h3>
                <p className="text-4xl font-bold text-green-400">78</p>
                <p className="text-sm text-gray-400 mt-2">Points</p>
              </div>
              <div className="text-center p-6 bg-red-900 rounded-lg border border-red-700">
                <h3 className="text-lg font-bold text-gray-200 mb-2">CON Side</h3>
                <p className="text-4xl font-bold text-red-400">65</p>
                <p className="text-sm text-gray-400 mt-2">Points</p>
              </div>
            </div>

            <div className="bg-gray-700 p-6 rounded-lg mb-6 border border-gray-600">
              <h3 className="font-bold text-white mb-2">AI Summary</h3>
              <p className="text-gray-300 text-sm leading-relaxed">
                The PRO side presented stronger evidence-based arguments with clear logical structure. 
                They effectively countered the main CON points about innovation freedom by demonstrating 
                historical precedents of successful regulation. However, the CON side raised valid concerns 
                about implementation challenges that deserve consideration.
              </p>
            </div>

            <div className="text-center mb-6">
              <div className="inline-flex items-center space-x-2 bg-green-900 text-green-300 px-6 py-3 rounded-full border border-green-700">
                <Trophy className="w-5 h-5" />
                <span className="font-bold">PRO Side Wins!</span>
              </div>
            </div>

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
};

// Main App
export default function App() {
  const [screen, setScreen] = useState('login');
  const [selectedGroupId, setSelectedGroupId] = useState(null);

  return (
    <AuthProvider>
      <AuthChecker screen={screen} setScreen={setScreen}>
        {screen === 'login' && <LoginScreen onNavigate={setScreen} />}
        {screen === 'groups' && (
          <GroupsScreen
            onNavigate={setScreen}
            onSelectGroup={(id) => {
              setSelectedGroupId(id);
              setScreen('debate');
            }}
          />
        )}
        {screen === 'debate' && selectedGroupId && (
          <DebateRoomScreen
            groupId={selectedGroupId}
            onBack={() => setScreen('groups')}
          />
        )}
      </AuthChecker>
    </AuthProvider>
  );
}

function AuthChecker({ screen, setScreen, children }) {
  const { user, loading } = useAuth();

  useEffect(() => {
    if (!loading && !user && screen !== 'login') {
      setScreen('login');
    }
  }, [user, loading, screen, setScreen]);

  if (loading) {
    return (
      <div className="min-h-screen bg-gray-900 flex items-center justify-center">
        <div className="text-center">
          <div className="animate-spin rounded-full h-12 w-12 border-b-2 border-purple-500 mx-auto"></div>
          <p className="mt-4 text-gray-400">Loading...</p>
        </div>
      </div>
    );
  }

  return children;
}