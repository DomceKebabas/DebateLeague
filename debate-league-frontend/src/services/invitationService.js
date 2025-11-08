const API_BASE = 'http://localhost:5024/api';

const getAuthHeader = () => {
  const token = localStorage.getItem('token');
  return token ? { 'Authorization': `Bearer ${token}` } : {};
};

const handleResponse = async (response) => {
  if (!response.ok) {
    const error = await response.json().catch(() => ({ message: 'Request failed' }));
    throw new Error(error.message || 'Request failed');
  }
  return response.json();
};

export const invitationService = {
  // Create invitation link
  createInvitation: async (groupId) => {
    const response = await fetch(`${API_BASE}/Invitation`, {
      method: 'POST',
      headers: {
        'Content-Type': 'application/json',
        ...getAuthHeader()
      },
      body: JSON.stringify({ groupId })
    });
    return handleResponse(response);
  },

  // Get group invitations
  getGroupInvitations: async (groupId) => {
    const response = await fetch(`${API_BASE}/Invitation/group/${groupId}`, {
      headers: getAuthHeader()
    });
    return handleResponse(response);
  },

  // Accept invitation
  acceptInvitation: async (code) => {
    const response = await fetch(`${API_BASE}/Invitation/${code}/accept`, {
      method: 'POST',
      headers: getAuthHeader()
    });
    return handleResponse(response);
  },

  // Revoke invitation
  revokeInvitation: async (code) => {
    const response = await fetch(`${API_BASE}/Invitation/${code}`, {
      method: 'DELETE',
      headers: getAuthHeader()
    });
    if (!response.ok) {
      throw new Error('Failed to revoke invitation');
    }
    return true;
  },

  // Invite by username
  inviteByUsername: async (groupId, username) => {
    const response = await fetch(`${API_BASE}/Invitation/invite-user`, {
      method: 'POST',
      headers: {
        'Content-Type': 'application/json',
        ...getAuthHeader()
      },
      body: JSON.stringify({ groupId, username })
    });
    return handleResponse(response);
  }
};
