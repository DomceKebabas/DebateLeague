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

export const turnService = {
  // Get current turn for a debate
  getCurrentTurn: async (debateId) => {
    const response = await fetch(`${API_BASE}/Turn/debate/${debateId}/current`, {
      headers: getAuthHeader()
    });
    return handleResponse(response);
  },

  // Get turn history
  getTurnHistory: async (debateId) => {
    const response = await fetch(`${API_BASE}/Turn/debate/${debateId}/history`, {
      headers: getAuthHeader()
    });
    return handleResponse(response);
  },

  // Check if it's user's turn
  isUsersTurn: async (debateId) => {
    const response = await fetch(`${API_BASE}/Turn/debate/${debateId}/is-my-turn`, {
      headers: getAuthHeader()
    });
    return handleResponse(response);
  },

  // Complete turn
  completeTurn: async (turnId) => {
    const response = await fetch(`${API_BASE}/Turn/${turnId}/complete`, {
      method: 'POST',
      headers: getAuthHeader()
    });
    return handleResponse(response);
  }
};
