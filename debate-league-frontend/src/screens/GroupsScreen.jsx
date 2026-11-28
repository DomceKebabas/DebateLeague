import React, { useEffect, useState } from 'react';
import { useAuth } from '../contexts/AuthContext';
import api from '../services/api';
import { useToast } from '../components/Toast';
import {
  errorMessage,
  useAcceptInvitation,
  useCreateGroup,
  useGroups,
  useLeaveGroup,
  useMyInvitations,
} from '../api/queries';
import { Users, Plus, LogOut, UserPlus, Copy, Check, Trash2 } from 'lucide-react';

const GroupsScreen = ({ onSelectGroup, onViewLeaderboard }) => {
  const { user, logout } = useAuth();
  const toast = useToast();
  const { data: groups = [], isLoading: groupsLoading } = useGroups();
  // Invitations sent to me by username wait here until I accept them.
  const { data: pendingInvitations = [], isLoading: invitationsLoading } = useMyInvitations();
  const loading = groupsLoading || invitationsLoading;
  const createGroup = useCreateGroup();
  const leaveGroup = useLeaveGroup();
  const acceptInvitation = useAcceptInvitation();
  const [showCreateGroup, setShowCreateGroup] = useState(false);
  const [showInvite, setShowInvite] = useState(false);
  const [selectedGroup, setSelectedGroup] = useState(null);
  const [newGroupName, setNewGroupName] = useState('');
  const [inviteUsername, setInviteUsername] = useState('');
  const [inviteCode, setInviteCode] = useState('');
  const [copiedCode, setCopiedCode] = useState(false);
  const [showJoinWithCode, setShowJoinWithCode] = useState(false);
  const [joinCode, setJoinCode] = useState('');

  useEffect(() => {
    if (!showInvite && !showJoinWithCode) return undefined;
    const onKeyDown = (event) => {
      if (event.key !== 'Escape') return;
      setShowInvite(false);
      setShowJoinWithCode(false);
    };
    window.addEventListener('keydown', onKeyDown);
    return () => window.removeEventListener('keydown', onKeyDown);
  }, [showInvite, showJoinWithCode]);

  const handleCreateGroup = async (e) => {
    e.preventDefault();
    if (!newGroupName.trim()) return;

    try {
      await createGroup.mutateAsync(newGroupName);
      setNewGroupName('');
      setShowCreateGroup(false);
    } catch (error) {
      console.error('Failed to create group:', error);
      toast.error(errorMessage(error, 'Failed to create group'));
    }
  };

  const handleGenerateInviteCode = async (groupId) => {
    try {
      const response = await api.post('/Invitation', { groupId });
      setInviteCode(response.data.code);
      setSelectedGroup(groupId);
      setShowInvite(true);
    } catch (error) {
      console.error('Failed to generate invite code:', error);
      toast.error('Failed to generate invite code');
    }
  };

  const handleInviteByUsername = async (e) => {
    e.preventDefault();
    if (!inviteUsername.trim() || !selectedGroup) return;

    try {
      await api.post('/Invitation/invite-user', {
        groupId: selectedGroup,
        username: inviteUsername,
      });
      setInviteUsername('');
      toast.success('Invitation sent! They can accept it from their groups page.');
    } catch (error) {
      console.error('Failed to send invitation:', error);
      toast.error(errorMessage(error, 'Failed to send invitation'));
    }
  };

  const handleCopyInviteCode = () => {
    navigator.clipboard.writeText(inviteCode);
    setCopiedCode(true);
    setTimeout(() => setCopiedCode(false), 2000);
  };

  const handleLeaveGroup = async (groupId) => {
    if (!window.confirm('Are you sure you want to leave this group?')) return;

    try {
      await leaveGroup.mutateAsync(groupId);
    } catch (error) {
      console.error('Failed to leave group:', error);
      toast.error(errorMessage(error, 'Failed to leave group'));
    }
  };

  const handleJoinWithCode = async (e) => {
    e.preventDefault();
    if (!joinCode.trim()) return;

    try {
      await acceptInvitation.mutateAsync(joinCode.trim());
      setJoinCode('');
      setShowJoinWithCode(false);
      toast.success('Successfully joined the group!');
    } catch (error) {
      console.error('Failed to join group:', error);
      toast.error(errorMessage(error, 'Invalid or expired invitation code'));
    }
  };

  const handleAcceptInvitation = async (code) => {
    try {
      await acceptInvitation.mutateAsync(code);
    } catch (error) {
      console.error('Failed to accept invitation:', error);
      toast.error(errorMessage(error, 'Failed to accept invitation'));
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
        {/* Invitations waiting for my answer */}
        {pendingInvitations.length > 0 && (
          <div className="mb-6 bg-white shadow-md rounded-lg p-4">
            <h2 className="text-lg font-bold text-gray-800 mb-3">Pending invitations</h2>
            <ul className="space-y-2">
              {pendingInvitations.map((invitation) => (
                <li key={invitation.id} className="flex items-center justify-between">
                  <span className="text-gray-700">
                    <strong>{invitation.createdByUsername}</strong> invited you to{' '}
                    <strong>{invitation.groupName}</strong>
                  </span>
                  <button
                    onClick={() => handleAcceptInvitation(invitation.code)}
                    className="px-4 py-2 bg-green-500 text-white rounded-lg hover:bg-green-600 transition"
                  >
                    Accept
                  </button>
                </li>
              ))}
            </ul>
          </div>
        )}

        {/* Create Group and Join with Code Buttons */}
        <div className="mb-6 flex gap-4">
          {showCreateGroup ? (
            <form onSubmit={handleCreateGroup} className="bg-white shadow-md rounded-lg p-4 flex-1">
              <input
                type="text"
                value={newGroupName}
                onChange={(e) => setNewGroupName(e.target.value)}
                placeholder="Enter group name..."
                aria-label="Group name"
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

          <button
            onClick={() => setShowJoinWithCode(true)}
            className="flex items-center gap-2 bg-green-500 text-white px-6 py-3 rounded-lg hover:bg-green-600 transition font-medium shadow-md"
          >
            <UserPlus size={20} />
            Join with Code
          </button>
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
            {groups.map((group) => (
              <div
                key={group.id}
                className="bg-white shadow-md rounded-lg p-6 hover:shadow-lg transition"
              >
                <div className="flex items-start justify-between mb-4">
                  <div className="flex items-center gap-2">
                    <Users className="text-blue-500" size={24} />
                    <h3 className="text-xl font-bold text-gray-800">{group.name}</h3>
                  </div>
                  {group.isOwner && (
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

                  {group.isOwner && (
                    <button
                      onClick={() => handleGenerateInviteCode(group.id)}
                      className="w-full flex items-center justify-center gap-2 bg-green-500 text-white py-2 px-4 rounded-lg hover:bg-green-600 transition"
                    >
                      <UserPlus size={16} />
                      Invite Members
                    </button>
                  )}

                  {!group.isOwner && (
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
            ))}
          </div>
        )}

        {/* Invite Modal */}
        {showInvite && (
          <div
            role="dialog"
            aria-modal="true"
            aria-label="Invite members"
            className="fixed inset-0 bg-black/50 flex items-center justify-center p-4 z-50"
          >
            <div className="bg-white rounded-lg p-6 max-w-md w-full">
              <h3 className="text-xl font-bold text-gray-800 mb-4">Invite Members</h3>

              {/* Invite by Code */}
              <div className="mb-6">
                <p className="text-sm text-gray-600 mb-2">Share this code:</p>
                <div className="flex gap-2">
                  <input
                    type="text"
                    value={inviteCode}
                    readOnly
                    aria-label="Invitation code"
                    className="flex-1 px-4 py-2 border border-gray-300 rounded-lg bg-gray-50"
                  />
                  <button
                    onClick={handleCopyInviteCode}
                    aria-label={copiedCode ? 'Invitation code copied' : 'Copy invitation code'}
                    className="flex items-center gap-2 bg-blue-500 text-white px-4 py-2 rounded-lg hover:bg-blue-600 transition"
                  >
                    {copiedCode ? <Check size={18} /> : <Copy size={18} />}
                  </button>
                </div>
              </div>

              {/* Invite by Username */}
              <form onSubmit={handleInviteByUsername} className="mb-4">
                <p className="text-sm text-gray-600 mb-2">Or invite by username:</p>
                <div className="flex gap-2">
                  <input
                    type="text"
                    value={inviteUsername}
                    onChange={(e) => setInviteUsername(e.target.value)}
                    placeholder="Enter username..."
                    aria-label="Username to invite"
                    className="flex-1 px-4 py-2 border border-gray-300 rounded-lg focus:ring-2 focus:ring-blue-500"
                  />
                  <button
                    type="submit"
                    className="bg-green-500 text-white px-4 py-2 rounded-lg hover:bg-green-600 transition"
                  >
                    Send
                  </button>
                </div>
              </form>

              <button
                onClick={() => {
                  setShowInvite(false);
                  setInviteCode('');
                  setInviteUsername('');
                }}
                className="w-full bg-gray-300 text-gray-700 py-2 px-4 rounded-lg hover:bg-gray-400 transition"
              >
                Close
              </button>
            </div>
          </div>
        )}

        {/* Join with Code Modal */}
        {showJoinWithCode && (
          <div
            role="dialog"
            aria-modal="true"
            aria-label="Join group with code"
            className="fixed inset-0 bg-black/50 flex items-center justify-center p-4 z-50"
          >
            <div className="bg-white rounded-lg p-6 max-w-md w-full">
              <h3 className="text-xl font-bold text-gray-800 mb-4">Join Group with Code</h3>

              <form onSubmit={handleJoinWithCode}>
                <p className="text-sm text-gray-600 mb-2">Enter the invitation code:</p>
                <input
                  type="text"
                  value={joinCode}
                  onChange={(e) => setJoinCode(e.target.value)}
                  placeholder="Enter invitation code..."
                  aria-label="Invitation code"
                  className="w-full px-4 py-2 border border-gray-300 rounded-lg mb-4 focus:ring-2 focus:ring-blue-500"
                  autoFocus
                />

                <div className="flex gap-2">
                  <button
                    type="submit"
                    className="flex-1 bg-green-500 text-white py-2 px-4 rounded-lg hover:bg-green-600 transition"
                  >
                    Join Group
                  </button>
                  <button
                    type="button"
                    onClick={() => {
                      setShowJoinWithCode(false);
                      setJoinCode('');
                    }}
                    className="px-4 py-2 bg-gray-300 text-gray-700 rounded-lg hover:bg-gray-400 transition"
                  >
                    Cancel
                  </button>
                </div>
              </form>
            </div>
          </div>
        )}
      </div>
    </div>
  );
};

export default GroupsScreen;
