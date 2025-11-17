import axios from 'axios';
import { API_BASE_URL } from '../utils/constants';

const api = axios.create({
  baseURL: API_BASE_URL,
  headers: {
    'Content-Type': 'application/json',
  },
});

// Add token to requests
api.interceptors.request.use(
  (config) => {
    const token = localStorage.getItem('token');
    if (token) {
      config.headers.Authorization = `Bearer ${token}`;
    }
    return config;
  },
  (error) => {
    return Promise.reject(error);
  }
);

// Handle 401 errors
api.interceptors.response.use(
  (response) => response,
  (error) => {
    if (error.response?.status === 401) {
      localStorage.removeItem('token');
      window.location.href = '/';
    }
    return Promise.reject(error);
  }
);

// Auth Service
export const authService = {
  login: async (email, password) => {
    const response = await api.post('/auth/login', { email, password });
    return response.data;
  },

  register: async (userData) => {
    const response = await api.post('/auth/register', userData);
    return response.data;
  },

  getCurrentUser: async () => {
    const response = await api.get('/auth/me');
    return response.data;
  },
};

// Group Service
export const groupService = {
  getAllGroups: async () => {
    const response = await api.get('/group');
    return response.data;
  },

  getGroupById: async (id) => {
    const response = await api.get(`/group/${id}`);
    return response.data;
  },

  createGroup: async (groupData) => {
    const response = await api.post('/group', groupData);
    return response.data;
  },

  updateGroup: async (id, groupData) => {
    const response = await api.put(`/group/${id}`, groupData);
    return response.data;
  },

  deleteGroup: async (id) => {
    await api.delete(`/group/${id}`);
  },

  joinGroup: async (groupId) => {
    const response = await api.post(`/group/${groupId}/join`);
    return response.data;
  },

  leaveGroup: async (groupId) => {
    const response = await api.post(`/group/${groupId}/leave`);
    return response.data;
  },

  getGroupMembers: async (groupId) => {
    const response = await api.get(`/group/${groupId}/members`);
    return response.data;
  },

  removeMember: async (groupId, userId) => {
    await api.delete(`/group/${groupId}/members/${userId}`);
  },
};

// Debate Service
export const debateService = {
  getActiveDebates: async (groupId = null) => {
    const response = await api.get('/debate/active', {
      params: groupId ? { groupId } : {}
    });
    return response.data;
  },

  getDebateById: async (id) => {
    const response = await api.get(`/debate/${id}`);
    return response.data;
  },

  createDebate: async (debateData) => {
    const response = await api.post('/debate', debateData);
    return response.data;
  },

  updateDebate: async (id, debateData) => {
    const response = await api.put(`/debate/${id}`, debateData);
    return response.data;
  },

  deleteDebate: async (id) => {
    await api.delete(`/debate/${id}`);
  },

  voteOnDebate: async (debateId, isPro) => {
    const response = await api.post(`/debate/${debateId}/vote`, {
      userId: '', // Will be overridden by backend
      isPro
    });
    return response.data;
  },

  getDebateArguments: async (debateId) => {
    const response = await api.get(`/debate/${debateId}/arguments`);
    return response.data;
  },

  getDebateResult: async (debateId) => {
    const response = await api.get(`/debate/${debateId}/result`);
    return response.data;
  },

  getDebateVotes: async (debateId) => {
    const response = await api.get(`/debate/${debateId}/votes`);
    return response.data;
  },
};

// Argument Service
export const argumentService = {
  createArgument: async (argumentData) => {
    const response = await api.post('/argument', argumentData);
    return response.data;
  },

  getArgumentById: async (id) => {
    const response = await api.get(`/argument/${id}`);
    return response.data;
  },

  updateArgument: async (id, argumentData) => {
    const response = await api.put(`/argument/${id}`, argumentData);
    return response.data;
  },

  deleteArgument: async (id) => {
    await api.delete(`/argument/${id}`);
  },
};

// Team Service
export const teamService = {
  createTeamsFromVotes: async (debateId) => {
    const response = await api.post(`/team/debate/${debateId}/create-teams`);
    return response.data;
  },

  getDebateTeams: async (debateId) => {
    const response = await api.get(`/team/debate/${debateId}`);
    return response.data;
  },

  getMyTeam: async (debateId) => {
    const response = await api.get(`/team/debate/${debateId}/my-team`);
    return response.data;
  },

  declineLeadership: async (teamId) => {
    const response = await api.post(`/team/${teamId}/decline-leadership`);
    return response.data;
  },

  updateWordUsage: async (memberId, wordsUsed) => {
    const response = await api.put(`/team/member/${memberId}/words`, { wordsUsed });
    return response.data;
  },

  canCreateTeams: async (debateId) => {
    const response = await api.get(`/team/debate/${debateId}/can-create`);
    return response.data;
  },
};

// Turn Service
export const turnService = {
  initializeFirstTurn: async (debateId) => {
    const response = await api.post(`/turn/debate/${debateId}/initialize`);
    return response.data;
  },

  getCurrentTurn: async (debateId) => {
    const response = await api.get(`/turn/debate/${debateId}/current`);
    return response.data;
  },

  getTurnHistory: async (debateId) => {
    const response = await api.get(`/turn/debate/${debateId}/history`);
    return response.data;
  },

  isMyTurn: async (debateId) => {
    const response = await api.get(`/turn/debate/${debateId}/is-my-turn`);
    return response.data;
  },

  completeTurn: async (turnId) => {
    const response = await api.post(`/turn/${turnId}/complete`);
    return response.data;
  },

  skipTurn: async (turnId) => {
    const response = await api.post(`/turn/${turnId}/skip`);
    return response.data;
  },
};

// Invitation Service
export const invitationService = {
  createInvitation: async (groupId) => {
    const response = await api.post('/invitation', { groupId });
    return response.data;
  },

  getGroupInvitations: async (groupId) => {
    const response = await api.get(`/invitation/group/${groupId}`);
    return response.data;
  },

  acceptInvitation: async (code) => {
    const response = await api.post(`/invitation/${code}/accept`);
    return response.data;
  },

  revokeInvitation: async (code) => {
    await api.delete(`/invitation/${code}`);
  },

  inviteByUsername: async (groupId, username) => {
    const response = await api.post('/invitation/invite-user', {
      groupId,
      username
    });
    return response.data;
  },
};

// Leaderboard Service
export const leaderboardService = {
  getGlobalLeaderboard: async (top = 100) => {
    const response = await api.get('/leaderboard/global', {
      params: { top }
    });
    return response.data;
  },

  getGroupLeaderboard: async (groupId, top = 100) => {
    const response = await api.get(`/leaderboard/group/${groupId}`, {
      params: { top }
    });
    return response.data;
  },

  getUserStats: async (userId, groupId = null) => {
    const response = await api.get(`/leaderboard/user/${userId}/stats`, {
      params: groupId ? { groupId } : {}
    });
    return response.data;
  },

  getUserRank: async (userId, groupId = null) => {
    const response = await api.get(`/leaderboard/user/${userId}/rank`, {
      params: groupId ? { groupId } : {}
    });
    return response.data;
  },
};

export default api;
