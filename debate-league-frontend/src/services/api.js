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
  
  // Handle 204 No Content
  if (response.status === 204) {
    return true;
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
      const token = localStorage.getItem('token');
      if (!token) {
        throw new Error('No token available');
      }
      
      const response = await fetch(`${API_BASE}/Auth/me`, {
        headers: {
          'Authorization': `Bearer ${token}`,
          'Content-Type': 'application/json'
        }
      });
      
      if (!response.ok) {
        if (response.status === 401) {
          localStorage.removeItem('token');
          throw new Error('Token expired');
        }
        throw new Error('Failed to fetch user');
      }
      
      return response.json();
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
    },

    getVotes: async (debateId) => {
      const response = await fetch(`${API_BASE}/Debate/${debateId}/votes`, {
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
      return handleResponse(response);
    }
  },

  messages: {
    getByGroup: async (groupId, skip = 0, take = 50) => {
      const response = await fetch(`${API_BASE}/Message/group/${groupId}?skip=${skip}&take=${take}`, {
        headers: getAuthHeader()
      });
      return handleResponse(response);
    },

    getByDebate: async (debateRoundId, skip = 0, take = 50) => {
      const response = await fetch(`${API_BASE}/Message/debate/${debateRoundId}?skip=${skip}&take=${take}`, {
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

    create: async (groupId, content, debateRoundId = null) => {
      const payload = { groupId, content };
      if (debateRoundId) {
        payload.debateRoundId = debateRoundId;
      }

      const response = await fetch(`${API_BASE}/Message`, {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
          ...getAuthHeader()
        },
        body: JSON.stringify(payload)
      });
      return handleResponse(response);
    },

    delete: async (id) => {
      const response = await fetch(`${API_BASE}/Message/${id}`, {
        method: 'DELETE',
        headers: getAuthHeader()
      });
      return handleResponse(response);
    }
  },

  teams: {
    getDebateTeams: async (debateId) => {
      const response = await fetch(`${API_BASE}/Team/debate/${debateId}`, {
        headers: getAuthHeader()
      });
      return handleResponse(response);
    },

    getUserTeam: async (debateId) => {
      const response = await fetch(`${API_BASE}/Team/debate/${debateId}/my-team`, {
        headers: getAuthHeader()
      });
      return handleResponse(response);
    },

    declineLeadership: async (teamId) => {
      const response = await fetch(`${API_BASE}/Team/${teamId}/decline-leadership`, {
        method: 'POST',
        headers: getAuthHeader()
      });
      return handleResponse(response);
    },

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
    },

    // NEW METHODS - BŪTINI!
    canCreateTeams: async (debateId) => {
      const response = await fetch(`${API_BASE}/Team/debate/${debateId}/can-create`, {
        headers: getAuthHeader()
      });
      return handleResponse(response);
    },
    
    createFromVotes: async (debateId) => {
      const response = await fetch(`${API_BASE}/Team/debate/${debateId}/create-teams`, {
        method: 'POST',
        headers: getAuthHeader()
      });
      return handleResponse(response);
    }
  },

  turns: {
    getCurrentTurn: async (debateId) => {
      const response = await fetch(`${API_BASE}/Turn/debate/${debateId}/current`, {
        headers: getAuthHeader()
      });
      return handleResponse(response);
    },

    getTurnHistory: async (debateId) => {
      const response = await fetch(`${API_BASE}/Turn/debate/${debateId}/history`, {
        headers: getAuthHeader()
      });
      return handleResponse(response);
    },

    isUsersTurn: async (debateId) => {
      const response = await fetch(`${API_BASE}/Turn/debate/${debateId}/is-my-turn`, {
        headers: getAuthHeader()
      });
      return handleResponse(response);
    },

    completeTurn: async (turnId) => {
      const response = await fetch(`${API_BASE}/Turn/${turnId}/complete`, {
        method: 'POST',
        headers: getAuthHeader()
      });
      return handleResponse(response);
    },

    initializeFirstTurn: async (debateId) => {
      const response = await fetch(`${API_BASE}/Turn/debate/${debateId}/initialize`, {
        method: 'POST',
        headers: getAuthHeader()
      });
      return handleResponse(response);
    }
  },

  invitations: {
    create: async (groupId) => {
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

    getGroupInvitations: async (groupId) => {
      const response = await fetch(`${API_BASE}/Invitation/group/${groupId}`, {
        headers: getAuthHeader()
      });
      return handleResponse(response);
    },

    accept: async (code) => {
      const response = await fetch(`${API_BASE}/Invitation/${code}/accept`, {
        method: 'POST',
        headers: getAuthHeader()
      });
      return handleResponse(response);
    },

    revoke: async (code) => {
      const response = await fetch(`${API_BASE}/Invitation/${code}`, {
        method: 'DELETE',
        headers: getAuthHeader()
      });
      return handleResponse(response);
    },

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
  },

  leaderboard: {
    getGroupLeaderboard: async (groupId, top = 100) => {
      const response = await fetch(`${API_BASE}/Leaderboard/group/${groupId}?top=${top}`, {
        headers: getAuthHeader()
      });
      return handleResponse(response);
    },

    getGlobalLeaderboard: async (top = 100) => {
      const response = await fetch(`${API_BASE}/Leaderboard/global?top=${top}`, {
        headers: getAuthHeader()
      });
      return handleResponse(response);
    },

    getUserStats: async (userId, groupId = null) => {
      const url = groupId 
        ? `${API_BASE}/Leaderboard/user/${userId}/stats?groupId=${groupId}`
        : `${API_BASE}/Leaderboard/user/${userId}/stats`;
      
      const response = await fetch(url, {
        headers: getAuthHeader()
      });
      return handleResponse(response);
    },

    getUserRank: async (userId, groupId) => {
      const response = await fetch(`${API_BASE}/Leaderboard/user/${userId}/rank?groupId=${groupId}`, {
        headers: getAuthHeader()
      });
      return handleResponse(response);
    }
  },

  evaluation: {
    getIndividualEvaluation: async (debateId, userId) => {
      const response = await fetch(`${API_BASE}/AI/individual/${debateId}/${userId}`, {
        headers: getAuthHeader()
      });
      return handleResponse(response);
    }
  }
};