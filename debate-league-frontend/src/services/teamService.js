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
  
  // FIXED: Handle 204 No Content
  if (response.status === 204) {
    return null;
  }
  
  return response.json();
};

export const teamService = {
  // Get teams for a debate
  getDebateTeams: async (debateId) => {
    const response = await fetch(`${API_BASE}/Team/debate/${debateId}`, {
      headers: getAuthHeader()
    });
    return handleResponse(response);
  },

  // Get user's team in a debate
  getUserTeam: async (debateId) => {
    const response = await fetch(`${API_BASE}/Team/debate/${debateId}/my-team`, {
      headers: getAuthHeader()
    });
    // FIXED: This can return 404 if user hasn't voted or teams not created yet
    // The hook will handle this gracefully
    return handleResponse(response);
  },

  // Decline leadership
  declineLeadership: async (teamId) => {
    const response = await fetch(`${API_BASE}/Team/${teamId}/decline-leadership`, {
      method: 'POST',
      headers: getAuthHeader()
    });
    return handleResponse(response);
  },

  // Update word usage
  updateWordUsage: async (teamMemberId, wordsUsed) => {
    const response = await fetch(`${API_BASE}/Team/member/${teamMemberId}/words`, {
      method: 'PUT',
      headers: {
        'Content-Type': 'application/json',
        ...getAuthHeader()
      },
      body: JSON.stringify({ wordsUsed })
    });
    return handleResponse(response);
  }
};