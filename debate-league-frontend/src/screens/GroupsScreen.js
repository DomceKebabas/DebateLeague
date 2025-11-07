import React, { useState, useEffect } from 'react';
import { MessageCircle, User, Users, LogOut } from 'lucide-react';
import { useAuth } from '../contexts/AuthContext';
import { api } from '../services/api';

export default function GroupsScreen({ onNavigate, onSelectGroup }) {
  const [groups, setGroups] = useState([]);
  const [showCreate, setShowCreate] = useState(false);
  const [newGroupName, setNewGroupName] = useState('');
  const { user, logout } = useAuth();

  useEffect(() => {
    api.groups.getAll().then(setGroups);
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
    <div className="min-h-screen bg-gray-50">
      {/* Header */}
      <div className="bg-white shadow">
        <div className="max-w-7xl mx-auto px-4 py-4 flex justify-between items-center">
          <div className="flex items-center space-x-3">
            <MessageCircle className="w-8 h-8 text-purple-600" />
            <h1 className="text-2xl font-bold text-gray-800">Debate League</h1>
          </div>
          <div className="flex items-center space-x-4">
            <div className="flex items-center space-x-2">
              <User className="w-5 h-5 text-gray-600" />
              <span className="text-gray-700">{user?.username}</span>
            </div>
            <button
              onClick={logout}
              className="flex items-center space-x-2 text-red-600 hover:text-red-700"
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
          <h2 className="text-2xl font-bold text-gray-800">Debate Groups</h2>
          <button
            onClick={() => setShowCreate(true)}
            className="bg-purple-600 text-white px-4 py-2 rounded-lg hover:bg-purple-700 transition"
          >
            Create Group
          </button>
        </div>

        {/* Create Group Modal */}
        {showCreate && (
          <div className="fixed inset-0 bg-black bg-opacity-50 flex items-center justify-center p-4 z-50">
            <div className="bg-white rounded-lg p-6 w-full max-w-md">
              <h3 className="text-xl font-bold mb-4">Create New Group</h3>
              <input
                type="text"
                value={newGroupName}
                onChange={(e) => setNewGroupName(e.target.value)}
                onKeyPress={(e) => e.key === 'Enter' && handleCreateGroup()}
                placeholder="Group name"
                className="w-full px-4 py-2 border border-gray-300 rounded-lg mb-4"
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
                  className="flex-1 bg-gray-200 text-gray-700 py-2 rounded-lg hover:bg-gray-300"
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
            <div key={group.id} className="bg-white rounded-lg shadow-md p-6 hover:shadow-lg transition">
              <div className="flex items-start justify-between mb-4">
                <div className="flex items-center space-x-3">
                  <Users className="w-10 h-10 text-purple-600" />
                  <div>
                    <h3 className="font-bold text-lg text-gray-800">{group.name}</h3>
                    <p className="text-sm text-gray-600">by {group.ownerName}</p>
                  </div>
                </div>
              </div>
              
              <div className="flex items-center justify-between">
                <span className="text-sm text-gray-600">{group.memberCount} members</span>
                <button
                  onClick={() => handleJoinGroup(group.id)}
                  className="bg-purple-600 text-white px-4 py-2 rounded-lg hover:bg-purple-700 transition text-sm"
                >
                  Join Debate
                </button>
              </div>
            </div>
          ))}
        </div>
      </div>
    </div>
  );
}
