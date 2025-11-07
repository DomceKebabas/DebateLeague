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

export const api = {
  auth: {
    login: async (email, password) => {
      const response = await fetch(`${API_BASE}/Auth/login`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ email, password })
      });
      return handleResponse(response);
    },
    
    register: async (username, email, password) => {
      const response = await fetch(`${API_BASE}/Auth/register`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ username, email, password })
      });
      return handleResponse(response);
    },
    
    getCurrentUser: async () => {
      const response = await fetch(`${API_BASE}/Auth/me`, {
        headers: getAuthHeader()
      });
      return handleResponse(response);
    }
  },

  groups: {
    getAll: async () => {
      const response = await fetch(`${API_BASE}/Group`, {
        headers: getAuthHeader()
      });
      return handleResponse(response);
    },
    
    getById: async (id) => {
      const response = await fetch(`${API_BASE}/Group/${id}`, {
        headers: getAuthHeader()
      });
      return handleResponse(response);
    },
    
    create: async (name, ownerId) => {
      const response = await fetch(`${API_BASE}/Group`, {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
          ...getAuthHeader()
        },
        body: JSON.stringify({ name, ownerId })
      });
      return handleResponse(response);
    },
    
    join: async (groupId) => {
      const response = await fetch(`${API_BASE}/Group/${groupId}/join`, {
        method: 'POST',
        headers: getAuthHeader()
      });
      return handleResponse(response);
    },
    
    leave: async (groupId) => {
      const response = await fetch(`${API_BASE}/Group/${groupId}/leave`, {
        method: 'POST',
        headers: getAuthHeader()
      });
      return handleResponse(response);
    },
    
    getMembers: async (groupId) => {
      const response = await fetch(`${API_BASE}/Group/${groupId}/members`, {
        headers: getAuthHeader()
      });
      return handleResponse(response);
    }
  },

  debates: {
    getActive: async (groupId = null) => {
      const url = groupId 
        ? `${API_BASE}/Debate/active?groupId=${groupId}`
        : `${API_BASE}/Debate/active`;
      const response = await fetch(url, {
        headers: getAuthHeader()
      });
      return handleResponse(response);
    },
    
    getById: async (id) => {
      const response = await fetch(`${API_BASE}/Debate/${id}`, {
        headers: getAuthHeader()
      });
      return handleResponse(response);
    },
    
    create: async (topic, startDate, endDate, groupId) => {
      const response = await fetch(`${API_BASE}/Debate`, {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
          ...getAuthHeader()
        },
        body: JSON.stringify({ topic, startDate, endDate, groupId })
      });
      return handleResponse(response);
    },
    
    vote: async (debateId, isPro) => {
      const response = await fetch(`${API_BASE}/Debate/${debateId}/vote`, {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
          ...getAuthHeader()
        },
        body: JSON.stringify({ isPro })
      });
      return handleResponse(response);
    },
    
    getArguments: async (debateId) => {
      const response = await fetch(`${API_BASE}/Debate/${debateId}/arguments`, {
        headers: getAuthHeader()
      });
      return handleResponse(response);
    },
    
    getResult: async (debateId) => {
      const response = await fetch(`${API_BASE}/Debate/${debateId}/result`, {
        headers: getAuthHeader()
      });
      return handleResponse(response);
    }
  },

  arguments: {
    create: async (debateRoundId, content, isPro, isAI = false) => {
      const response = await fetch(`${API_BASE}/Argument`, {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
          ...getAuthHeader()
        },
        body: JSON.stringify({ debateRoundId, content, isPro, isAI })
      });
      return handleResponse(response);
    },
    
    getById: async (id) => {
      const response = await fetch(`${API_BASE}/Argument/${id}`, {
        headers: getAuthHeader()
      });
      return handleResponse(response);
    },
    
    update: async (id, content) => {
      const response = await fetch(`${API_BASE}/Argument/${id}`, {
        method: 'PUT',
        headers: {
          'Content-Type': 'application/json',
          ...getAuthHeader()
        },
        body: JSON.stringify({ content })
      });
      return handleResponse(response);
    },
    
    delete: async (id) => {
      const response = await fetch(`${API_BASE}/Argument/${id}`, {
        method: 'DELETE',
        headers: getAuthHeader()
      });
      if (!response.ok) {
        throw new Error('Failed to delete argument');
      }
      return true;
    }
  },

  messages: {
    getByGroup: async (groupId, skip = 0, take = 50) => {
      const response = await fetch(`${API_BASE}/Message/group/${groupId}?skip=${skip}&take=${take}`, {
        headers: getAuthHeader()
      });
      return handleResponse(response);
    },
    
    getById: async (id) => {
      const response = await fetch(`${API_BASE}/Message/${id}`, {
        headers: getAuthHeader()
      });
      return handleResponse(response);
    },
    
    create: async (groupId, content) => {
      const response = await fetch(`${API_BASE}/Message`, {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
          ...getAuthHeader()
        },
        body: JSON.stringify({ groupId, content })
      });
      return handleResponse(response);
    },
    
    delete: async (id) => {
      const response = await fetch(`${API_BASE}/Message/${id}`, {
        method: 'DELETE',
        headers: getAuthHeader()
      });
      if (!response.ok) {
        throw new Error('Failed to delete message');
      }
      return true;
    }
  }
};