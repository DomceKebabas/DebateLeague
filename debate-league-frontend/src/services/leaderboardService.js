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

export const leaderboardService = {
  // Get group leaderboard
  getGroupLeaderboard: async (groupId, top = 100) => {
    const response = await fetch(`${API_BASE}/Leaderboard/group/${groupId}?top=${top}`, {
      headers: getAuthHeader()
    });
    return handleResponse(response);
  },

  // Get global leaderboard
  getGlobalLeaderboard: async (top = 100) => {
    const response = await fetch(`${API_BASE}/Leaderboard/global?top=${top}`, {
      headers: getAuthHeader()
    });
    return handleResponse(response);
  },

  // Get user stats
  getUserStats: async (userId, groupId = null) => {
    const url = groupId 
      ? `${API_BASE}/Leaderboard/user/${userId}/stats?groupId=${groupId}`
      : `${API_BASE}/Leaderboard/user/${userId}/stats`;
    
    const response = await fetch(url, {
      headers: getAuthHeader()
    });
    return handleResponse(response);
  },

  // Get user rank in group
  getUserRank: async (userId, groupId) => {
    const response = await fetch(`${API_BASE}/Leaderboard/user/${userId}/rank?groupId=${groupId}`, {
      headers: getAuthHeader()
    });
    return handleResponse(response);
  }
};
