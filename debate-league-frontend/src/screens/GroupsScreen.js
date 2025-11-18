import React, { useState, useEffect } from 'react';
import { useAuth } from '../contexts/AuthContext';
import api from '../services/api';
import { Users, Plus, LogOut, UserPlus, Trash2 } from 'lucide-react';

const GroupsScreen = ({ onNavigate, onSelectGroup, onViewLeaderboard }) => {
  const { user, logout } = useAuth();
  const [groups, setGroups] = useState([]);
  const [loading, setLoading] = useState(true);
  const [showCreateGroup, setShowCreateGroup] = useState(false);
  const [showInvite, setShowInvite] = useState(false);
  const [selectedGroup, setSelectedGroup] = useState(null);
  const [newGroupName, setNewGroupName] = useState('');
  const [inviteEmail, setInviteEmail] = useState('');

  useEffect(() => {
    fetchGroups();
  }, []);

  const fetchGroups = async () => {
    try {
      setLoading(true);
      const response = await api.get('/Group');
      setGroups(response.data || []);
    } catch (error) {
      console.error('Failed to fetch groups:', error);
    } finally {
      setLoading(false);
    }
  };

  const handleCreateGroup = async (e) => {
    e.preventDefault();
    if (!newGroupName.trim()) return;

    try {
      await api.post('/Group', { name: newGroupName });
      setNewGroupName('');
      setShowCreateGroup(false);
      await fetchGroups();
    } catch (error) {
      console.error('Failed to create group:', error);
      alert(error.response?.data?.message || 'Failed to create group');
    }
  };

  const handleInviteByEmail = async (e) => {
    e.preventDefault();
    if (!inviteEmail.trim() || !selectedGroup) return;

    try {
      await api.post(`/Group/${selectedGroup}/invite`, {
        userEmail: inviteEmail,
      });
      setInviteEmail('');
      setShowInvite(false);
      alert('Member invited successfully!');
      await fetchGroups(); // Refresh to update member count
    } catch (error) {
      console.error('Failed to invite member:', error);
      alert(error.response?.data?.message || 'Failed to invite member');
    }
  };

  const handleLeaveGroup = async (groupId) => {
    if (!window.confirm('Are you sure you want to leave this group?')) return;

    try {
      await api.post(`/Group/${groupId}/leave`);
      await fetchGroups();
    } catch (error) {
      console.error('Failed to leave group:', error);
      alert(error.response?.data?.message || 'Failed to leave group');
    }
  };

  if (loading) {
    return (
      <div className="min-h-screen bg-gray-100 flex items-center justify-center">
        <div className="text-center">
          <div className="animate-spin rounded-full h-12 w-12 border-b-2 border-blue-500 mx-auto mb-4"></div>
          <p className="text-gray-600">Loading groups...</p>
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
            <div>
              <h1 className="text-2xl font-bold text-gray-800">Debate League</h1>
              <p className="text-sm text-gray-600">Welcome, {user?.username}!</p>
            </div>
            <button
              onClick={logout}
              className="flex items-center gap-2 px-4 py-2 bg-red-500 text-white hover:bg-red-600 rounded-lg transition"
            >
              <LogOut size={18} />
              Logout
            </button>
          </div>
        </div>
      </div>

      <div className="container mx-auto px-4 py-6">
        {/* Create Group Button */}
        <div className="mb-6">
          {showCreateGroup ? (
            <form onSubmit={handleCreateGroup} className="bg-white shadow-md rounded-lg p-4">
              <input
                type="text"
                value={newGroupName}
                onChange={(e) => setNewGroupName(e.target.value)}
                placeholder="Enter group name..."
                className="w-full px-4 py-2 border border-gray-300 rounded-lg mb-3 focus:ring-2 focus:ring-blue-500"
                autoFocus
              />
              <div className="flex gap-2">
                <button
                  type="submit"
                  className="flex-1 bg-blue-500 text-white py-2 px-4 rounded-lg hover:bg-blue-600 transition"
                >
                  Create Group
                </button>
                <button
                  type="button"
                  onClick={() => setShowCreateGroup(false)}
                  className="px-4 py-2 bg-gray-300 text-gray-700 rounded-lg hover:bg-gray-400 transition"
                >
                  Cancel
                </button>
              </div>
            </form>
          ) : (
            <button
              onClick={() => setShowCreateGroup(true)}
              className="flex items-center gap-2 bg-blue-500 text-white px-6 py-3 rounded-lg hover:bg-blue-600 transition font-medium shadow-md"
            >
              <Plus size={20} />
              Create New Group
            </button>
          )}
        </div>

        {/* Groups List */}
        {groups.length === 0 ? (
          <div className="bg-white shadow-md rounded-lg p-8 text-center">
            <Users className="mx-auto mb-4 text-gray-400" size={64} />
            <h2 className="text-2xl font-bold text-gray-800 mb-2">No Groups Yet</h2>
            <p className="text-gray-600">Create your first group to start debating!</p>
          </div>
        ) : (
          <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
            {groups.map((group) => {
              const isOwner = group.ownerId === user?.id;
              return (
                <div
                  key={group.id}
                  className="bg-white shadow-md rounded-lg p-6 hover:shadow-lg transition"
                >
                  <div className="flex items-start justify-between mb-4">
                    <div className="flex items-center gap-2">
                      <Users className="text-blue-500" size={24} />
                      <h3 className="text-xl font-bold text-gray-800">{group.name}</h3>
                    </div>
                    {isOwner && (
                      <span className="text-xs bg-yellow-400 text-yellow-900 px-2 py-1 rounded font-semibold">
                        Owner
                      </span>
                    )}
                  </div>

                  <div className="text-sm text-gray-600 mb-4">
                    <p>Members: {group.memberCount || 0}</p>
                    <p className="text-xs text-gray-400 mt-1">
                      Created: {new Date(group.createdAt).toLocaleDateString()}
                    </p>
                  </div>

                  <div className="space-y-2">
                    <button
                      onClick={() => onSelectGroup(group.id)}
                      className="w-full bg-blue-500 text-white py-2 px-4 rounded-lg hover:bg-blue-600 transition"
                    >
                      Enter Debate Room
                    </button>

                    <button
                      onClick={() => onViewLeaderboard(group.id)}
                      className="w-full bg-purple-500 text-white py-2 px-4 rounded-lg hover:bg-purple-600 transition"
                    >
                      View Leaderboard
                    </button>

                    {isOwner && (
                      <button
                        onClick={() => {
                          setSelectedGroup(group.id);
                          setShowInvite(true);
                        }}
                        className="w-full flex items-center justify-center gap-2 bg-green-500 text-white py-2 px-4 rounded-lg hover:bg-green-600 transition"
                      >
                        <UserPlus size={16} />
                        Invite Members
                      </button>
                    )}

                    {!isOwner && (
                      <button
                        onClick={() => handleLeaveGroup(group.id)}
                        className="w-full flex items-center justify-center gap-2 bg-red-500 text-white py-2 px-4 rounded-lg hover:bg-red-600 transition"
                      >
                        <Trash2 size={16} />
                        Leave Group
                      </button>
                    )}
                  </div>
                </div>
              );
            })}
          </div>
        )}

        {/* Invite Modal */}
        {showInvite && (
          <div className="fixed inset-0 bg-black bg-opacity-50 flex items-center justify-center p-4 z-50">
            <div className="bg-white rounded-lg p-6 max-w-md w-full">
              <h3 className="text-xl font-bold text-gray-800 mb-4">Invite Member to Group</h3>

              {/* Invite by Email */}
              <form onSubmit={handleInviteByEmail} className="mb-4">
                <p className="text-sm text-gray-600 mb-2">Enter the email address of the user you want to invite:</p>
                <div className="space-y-3">
                  <input
                    type="email"
                    value={inviteEmail}
                    onChange={(e) => setInviteEmail(e.target.value)}
                    placeholder="user@example.com"
                    className="w-full px-4 py-2 border border-gray-300 rounded-lg focus:ring-2 focus:ring-blue-500"
                    required
                  />
                  <button
                    type="submit"
                    className="w-full bg-green-500 text-white px-4 py-3 rounded-lg hover:bg-green-600 transition font-medium"
                  >
                    Send Invitation
                  </button>
                </div>
              </form>

              <button
                onClick={() => {
                  setShowInvite(false);
                  setInviteEmail('');
                }}
                className="w-full bg-gray-300 text-gray-700 py-2 px-4 rounded-lg hover:bg-gray-400 transition"
              >
                Close
              </button>
            </div>
          </div>
        )}
      </div>
    </div>
  );
};

export default GroupsScreen;
