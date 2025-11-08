import React, { useState } from 'react';
import { Copy, Check, Link as LinkIcon, User } from 'lucide-react';
import Modal from '../common/Modal';
import { invitationService } from '../../services/invitationService';

export default function InvitationModal({ isOpen, onClose, groupId }) {
  const [inviteLink, setInviteLink] = useState('');
  const [copied, setCopied] = useState(false);
  const [username, setUsername] = useState('');
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');

  const handleGenerateLink = async () => {
    try {
      setLoading(true);
      setError('');
      const invitation = await invitationService.createInvitation(groupId);
      setInviteLink(`${window.location.origin}/invite/${invitation.code}`);
    } catch (err) {
      setError(err.message);
    } finally {
      setLoading(false);
    }
  };

  const handleCopyLink = () => {
    navigator.clipboard.writeText(inviteLink);
    setCopied(true);
    setTimeout(() => setCopied(false), 2000);
  };

  const handleInviteByUsername = async () => {
    if (!username.trim()) return;
    
    try {
      setLoading(true);
      setError('');
      await invitationService.inviteByUsername(groupId, username);
      setUsername('');
      alert('Invitation sent successfully!');
    } catch (err) {
      setError(err.message);
    } finally {
      setLoading(false);
    }
  };

  return (
    <Modal isOpen={isOpen} onClose={onClose} title="Invite Members">
      <div className="space-y-6">
        {error && (
          <div className="bg-red-900 bg-opacity-20 border border-red-700 text-red-200 px-4 py-3 rounded-lg">
            {error}
          </div>
        )}

        {/* Invite by Username */}
        <div className="bg-gray-700 rounded-lg p-4">
          <div className="flex items-center space-x-2 mb-3">
            <User className="w-5 h-5 text-purple-400" />
            <h3 className="font-semibold text-white">Invite by Username</h3>
          </div>
          <div className="flex space-x-2">
            <input
              type="text"
              value={username}
              onChange={(e) => setUsername(e.target.value)}
              placeholder="Enter username..."
              className="flex-1 px-4 py-2 bg-gray-600 border border-gray-500 rounded-lg text-white focus:ring-2 focus:ring-purple-500 focus:border-transparent"
            />
            <button
              onClick={handleInviteByUsername}
              disabled={!username.trim() || loading}
              className="bg-purple-600 px-6 py-2 rounded-lg text-white hover:bg-purple-700 transition disabled:opacity-50"
            >
              Send Invite
            </button>
          </div>
        </div>

        {/* Invitation Link */}
        <div className="bg-gray-700 rounded-lg p-4">
          <div className="flex items-center space-x-2 mb-3">
            <LinkIcon className="w-5 h-5 text-purple-400" />
            <h3 className="font-semibold text-white">Invitation Link</h3>
          </div>
          <div className="space-y-3">
            {!inviteLink ? (
              <button
                onClick={handleGenerateLink}
                disabled={loading}
                className="w-full bg-purple-600 px-6 py-2 rounded-lg text-white hover:bg-purple-700 transition disabled:opacity-50"
              >
                {loading ? 'Generating...' : 'Generate Link'}
              </button>
            ) : (
              <div className="flex space-x-2">
                <input
                  type="text"
                  value={inviteLink}
                  readOnly
                  className="flex-1 px-4 py-2 bg-gray-600 border border-gray-500 rounded-lg text-white"
                />
                <button
                  onClick={handleCopyLink}
                  className="bg-gray-600 px-4 py-2 rounded-lg hover:bg-gray-500 flex items-center space-x-2"
                >
                  {copied ? (
                    <>
                      <Check className="w-4 h-4 text-green-400" />
                      <span className="text-green-400">Copied!</span>
                    </>
                  ) : (
                    <>
                      <Copy className="w-4 h-4 text-gray-300" />
                      <span className="text-gray-300">Copy</span>
                    </>
                  )}
                </button>
              </div>
            )}
          </div>
        </div>

        <div className="text-sm text-gray-400">
          <p>Share this link with people you want to invite to your group.</p>
          <p className="mt-1">The link expires in 7 days.</p>
        </div>
      </div>
    </Modal>
  );
}
