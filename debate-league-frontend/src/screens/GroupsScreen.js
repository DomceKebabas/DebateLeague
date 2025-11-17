import React, { useState, useEffect, useRef } from 'react';
import { MessageCircle, User, Users, LogOut, Star, Clock, Plus, UserPlus, Trophy, Hash, RefreshCw } from 'lucide-react';
import { useAuth } from '../contexts/AuthContext';
import { api } from '../services/api';
import { signalRService } from '../services/signalRService';
import { formatTimeRemaining } from '../utils/formatters';
import InvitationModal from '../components/groups/InvitationModal';

export default function GroupsScreen({ onNavigate, onSelectGroup, onViewLeaderboard }) {
  const [groups, setGroups] = useState([]);
  const [groupDebates, setGroupDebates] = useState({});
  const [showCreate, setShowCreate] = useState(false);
  const [showCreateDebate, setShowCreateDebate] = useState(false);
  const [showInviteModal, setShowInviteModal] = useState(false);
  const [showJoinModal, setShowJoinModal] = useState(false);
  const [selectedGroupForDebate, setSelectedGroupForDebate] = useState(null);
  const [selectedGroupForInvite, setSelectedGroupForInvite] = useState(null);
  const [newGroupName, setNewGroupName] = useState('');
  const [newDebateTopic, setNewDebateTopic] = useState('');
  const [debateDuration, setDebateDuration] = useState('1440');
  const [joinCode, setJoinCode] = useState('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState(null);
  const [refreshing, setRefreshing] = useState(false);
  const { user, logout, token } = useAuth();
  const autoRefreshInterval = useRef(null);

  useEffect(() => {
    loadGroups();
    
    // Setup auto-refresh every 10 seconds
    autoRefreshInterval.current = setInterval(() => {
      loadGroups(true); // Silent refresh
    }, 10000);

    // Setup SignalR for real-time updates
    if (token) {
      setupSignalR();
    }

    return () => {
      if (autoRefreshInterval.current) {
        clearInterval(autoRefreshInterval.current);
      }
      cleanupSignalR();
    };
  }, [token]);

  const setupSignalR = async () => {
    try {
      if (!signalRService.isConnected()) {
        await signalRService.connect(token);
      }

      // Listen for group membership changes
      const unsubscribeUserJoined = signalRService.onUserJoined(() => {
        console.log('User joined - refreshing groups');
        loadGroups(true);
      });

      return () => {
        unsubscribeUserJoined();
      };
    } catch (err) {
      console.error('SignalR setup failed:', err);
    }
  };

  const cleanupSignalR = async () => {
    // Don't disconnect completely as we might use it in other screens
  };

  const loadGroups = async (silent = false) => {
    try {
      if (!silent) {
        setLoading(true);
      } else {
        setRefreshing(true);
      }
      setError(null);
      
      const allGroups = await api.groups.getAll();
      
      const userGroups = [];
      for (const group of allGroups) {
        const members = await api.groups.getMembers(group.id);
        const isMember = members.some(member => member.userId === user.id);
        if (isMember) {
          userGroups.push(group);
        }
      }
      
      setGroups(userGroups);
      
      const debates = {};
      for (const group of userGroups) {
        try {
          const activeDebates = await api.debates.getActive(group.id);
          if (activeDebates.length > 0) {
            debates[group.id] = activeDebates[0];
          }
        } catch (err) {
          console.error(`Failed to load debates for group ${group.id}:`, err);
        }
      }
      setGroupDebates(debates);
    } catch (err) {
      setError(err.message || 'Failed to load groups');
      console.error('Failed to load groups:', err);
    } finally {
      if (!silent) {
        setLoading(false);
      } else {
        setRefreshing(false);
      }
    }
  };

  const handleCreateGroup = async () => {
    if (!newGroupName.trim()) return;
    
    try {
      const group = await api.groups.create(newGroupName, user.id);
      setGroups([...groups, group]);
      setNewGroupName('');
      setShowCreate(false);
      await loadGroups();
    } catch (err) {
      alert('Failed to create group: ' + err.message);
    }
  };

  const handleCreateDebate = async () => {
    if (!newDebateTopic.trim() || !selectedGroupForDebate) return;

    try {
      const now = new Date();
      // Subtract 2 seconds to account for network latency and ensure debate starts as Active
      const startDate = new Date(now.getTime() - 2000).toISOString();
      const endDate = new Date(now.getTime() + parseInt(debateDuration) * 60000).toISOString();
      
      await api.debates.create(
        newDebateTopic,
        startDate,
        endDate,
        selectedGroupForDebate.toString()
      );
      
      await loadGroups();
      
      setNewDebateTopic('');
      setDebateDuration('1440');
      setShowCreateDebate(false);
      setSelectedGroupForDebate(null);
      
      alert('Debate created successfully! Members can now vote PRO or CON.');
    } catch (err) {
      alert('Failed to create debate: ' + err.message);
      console.error('Create debate error:', err);
    }
  };

  const handleJoinWithCode = async () => {
    if (!joinCode.trim()) return;
    
    try {
      await api.invitations.accept(joinCode.trim().toUpperCase());
      setJoinCode('');
      setShowJoinModal(false);
      await loadGroups();
      alert('Successfully joined group!');
    } catch (err) {
      alert('Failed to join group: ' + err.message);
    }
  };

  const openCreateDebateModal = (groupId) => {
    setSelectedGroupForDebate(groupId);
    setShowCreateDebate(true);
  };

  const openInviteModal = (groupId) => {
    setSelectedGroupForInvite(groupId);
    setShowInviteModal(true);
  };

  const handleJoinGroup = (groupId) => {
    onSelectGroup(groupId);
  };

  const handleManualRefresh = () => {
    loadGroups(false);
  };

  if (loading) {
    return (
      <div className="min-h-screen bg-gray-900 flex items-center justify-center">
        <div className="text-center">
          <div className="animate-spin rounded-full h-12 w-12 border-b-2 border-purple-500 mx-auto"></div>
          <p className="mt-4 text-gray-400">Loading groups...</p>
        </div>
      </div>
    );
  }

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
            <button
              onClick={handleManualRefresh}
              disabled={refreshing}
              className="flex items-center space-x-2 bg-gray-700 px-4 py-2 rounded-lg hover:bg-gray-600 transition disabled:opacity-50"
              title="Refresh groups"
            >
              <RefreshCw className={`w-5 h-5 text-gray-300 ${refreshing ? 'animate-spin' : ''}`} />
            </button>
            <button
              onClick={() => onViewLeaderboard(null)}
              className="flex items-center space-x-2 bg-gray-700 px-4 py-2 rounded-lg hover:bg-gray-600 transition"
            >
              <Trophy className="w-5 h-5 text-yellow-400" />
              <span className="text-white">Leaderboard</span>
            </button>
            <div className="flex items-center space-x-2 bg-gray-700 px-4 py-2 rounded-lg">
              <Star className="w-5 h-5 text-yellow-500" />
              <span className="text-white font-semibold">{user?.totalScore || 0}</span>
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
        {error && (
          <div className="bg-red-900 border border-red-700 text-red-200 px-4 py-3 rounded-lg mb-6">
            {error}
          </div>
        )}

        <div className="flex justify-between items-center mb-6">
          <h2 className="text-2xl font-bold text-white">Your Groups</h2>
          <div className="flex space-x-2">
            <button
              onClick={() => setShowJoinModal(true)}
              className="bg-gray-700 text-white px-4 py-2 rounded-lg hover:bg-gray-600 transition flex items-center space-x-2"
            >
              <Hash className="w-5 h-5" />
              <span>Join with Code</span>
            </button>
            <button
              onClick={() => setShowCreate(true)}
              className="bg-purple-600 text-white px-4 py-2 rounded-lg hover:bg-purple-700 transition flex items-center space-x-2"
            >
              <Plus className="w-5 h-5" />
              <span>Create Group</span>
            </button>
          </div>
        </div>

        {/* Join with Code Modal */}
        {showJoinModal && (
          <div className="fixed inset-0 bg-black bg-opacity-70 flex items-center justify-center p-4 z-50">
            <div className="bg-gray-800 rounded-lg p-6 w-full max-w-md border border-purple-700">
              <h3 className="text-xl font-bold mb-4 text-white">Join Group with Code</h3>
              <p className="text-sm text-gray-400 mb-4">
                Enter the invitation code you received to join a group.
              </p>
              <input
                type="text"
                value={joinCode}
                onChange={(e) => setJoinCode(e.target.value.toUpperCase())}
                onKeyPress={(e) => e.key === 'Enter' && handleJoinWithCode()}
                placeholder="Enter code (e.g., ABC12345)"
                maxLength={8}
                className="w-full px-4 py-2 bg-gray-700 border border-gray-600 rounded-lg mb-4 text-white uppercase text-center text-lg font-mono"
              />
              <div className="flex space-x-2">
                <button
                  onClick={handleJoinWithCode}
                  disabled={!joinCode.trim()}
                  className="flex-1 bg-purple-600 text-white py-2 rounded-lg hover:bg-purple-700 disabled:opacity-50 disabled:cursor-not-allowed"
                >
                  Join Group
                </button>
                <button
                  onClick={() => {
                    setShowJoinModal(false);
                    setJoinCode('');
                  }}
                  className="flex-1 bg-gray-700 text-gray-300 py-2 rounded-lg hover:bg-gray-600"
                >
                  Cancel
                </button>
              </div>
            </div>
          </div>
        )}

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

        {/* Create Debate Modal */}
        {showCreateDebate && (
          <div className="fixed inset-0 bg-black bg-opacity-70 flex items-center justify-center p-4 z-50">
            <div className="bg-gray-800 rounded-lg p-6 w-full max-w-md border border-purple-700">
              <h3 className="text-xl font-bold mb-4 text-white">Create New Debate</h3>
              
              <div className="mb-4">
                <label className="block text-sm font-medium text-gray-300 mb-2">Debate Topic</label>
                <input
                  type="text"
                  value={newDebateTopic}
                  onChange={(e) => setNewDebateTopic(e.target.value)}
                  placeholder="e.g., Should AI be regulated?"
                  className="w-full px-4 py-2 bg-gray-700 border border-gray-600 rounded-lg text-white"
                />
              </div>

              <div className="mb-4">
                <label className="block text-sm font-medium text-gray-300 mb-2">Duration</label>
                <select
                  value={debateDuration}
                  onChange={(e) => setDebateDuration(e.target.value)}
                  className="w-full px-4 py-2 bg-gray-700 border border-gray-600 rounded-lg text-white"
                >
                  <option value="60">1 hour</option>
                  <option value="180">3 hours</option>
                  <option value="360">6 hours</option>
                  <option value="720">12 hours</option>
                  <option value="1440">24 hours (recommended)</option>
                </select>
              </div>

              <div className="mb-4 bg-blue-900 bg-opacity-20 border border-blue-700 rounded-lg p-3">
                <p className="text-sm text-blue-200">
                  <strong>Note:</strong> After creating the debate, members will have time to vote PRO or CON. 
                  Teams will be automatically created once voting is complete.
                </p>
              </div>

              <div className="flex space-x-2">
                <button
                  onClick={handleCreateDebate}
                  className="flex-1 bg-purple-600 text-white py-2 rounded-lg hover:bg-purple-700"
                >
                  Create Debate
                </button>
                <button
                  onClick={() => {
                    setShowCreateDebate(false);
                    setSelectedGroupForDebate(null);
                    setNewDebateTopic('');
                  }}
                  className="flex-1 bg-gray-700 text-gray-300 py-2 rounded-lg hover:bg-gray-600"
                >
                  Cancel
                </button>
              </div>
            </div>
          </div>
        )}

        {/* Invitation Modal */}
        <InvitationModal
          isOpen={showInviteModal}
          onClose={() => {
            setShowInviteModal(false);
            setSelectedGroupForInvite(null);
          }}
          groupId={selectedGroupForInvite}
        />

        {/* Groups Grid */}
        {groups.length === 0 ? (
          <div className="text-center py-12">
            <Users className="w-16 h-16 text-gray-600 mx-auto mb-4" />
            <p className="text-gray-400 mb-4">No groups yet. Create one or join with a code!</p>
          </div>
        ) : (
          <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6">
            {groups.map((group) => {
              const debate = groupDebates[group.id];
              const hasActiveDebate = debate && debate.status === 'Active';
              const isOwner = user && group.ownerId === user.id;
              
              return (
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
                  
                  {hasActiveDebate ? (
                    <div className="bg-gray-700 rounded-lg p-4 mb-4">
                      <div className="flex items-center space-x-2 mb-2">
                        <Clock className="w-4 h-4 text-purple-400" />
                        <span className="text-xs text-purple-400">
                          {formatTimeRemaining(debate.endDate)}
                        </span>
                      </div>
                      <p className="text-sm text-gray-300 font-medium mb-2">Active Debate:</p>
                      <p className="text-white text-sm">{debate.topic}</p>
                    </div>
                  ) : (
                    <div className="bg-gray-700 rounded-lg p-4 mb-4">
                      <p className="text-sm text-gray-400 mb-2">No active debate</p>
                      {isOwner && (
                        <button
                          onClick={() => openCreateDebateModal(group.id)}
                          className="flex items-center space-x-1 text-purple-400 hover:text-purple-300 text-sm"
                        >
                          <Plus className="w-4 h-4" />
                          <span>Start a debate</span>
                        </button>
                      )}
                    </div>
                  )}
                  
                  <div className="space-y-2">
                    <button
                      onClick={() => handleJoinGroup(group.id)}
                      className="w-full py-2 rounded-lg transition text-sm font-medium bg-purple-600 text-white hover:bg-purple-700"
                    >
                      View Group
                    </button>
                    
                    {isOwner && (
                      <button
                        onClick={() => openInviteModal(group.id)}
                        className="w-full py-2 rounded-lg transition text-sm font-medium bg-gray-700 text-gray-300 hover:bg-gray-600 flex items-center justify-center space-x-2"
                      >
                        <UserPlus className="w-4 h-4" />
                        <span>Invite Members</span>
                      </button>
                    )}

                    <button
                      onClick={() => onViewLeaderboard(group.id)}
                      className="w-full py-2 rounded-lg transition text-sm font-medium bg-gray-700 text-gray-300 hover:bg-gray-600 flex items-center justify-center space-x-2"
                    >
                      <Trophy className="w-4 h-4" />
                      <span>Leaderboard</span>
                    </button>
                  </div>
                </div>
              );
            })}
          </div>
        )}
      </div>
    </div>
  );
}