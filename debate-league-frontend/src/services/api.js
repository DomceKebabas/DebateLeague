const API_BASE = 'http://localhost:5024/api';

export const api = {
  auth: {
    login: async (email, password) => {
      return { user: { id: '1', username: 'TestUser', email }, token: 'mock-token' };
    },
    register: async (username, email, password) => {
      return { user: { id: '1', username, email }, token: 'mock-token' };
    },
    getCurrentUser: async (token) => {
      return { id: '1', username: 'TestUser', email: 'test@test.com' };
    }
  },
  groups: {
    getAll: async () => {
      return [
        { id: 1, name: 'Philosophy Debates', ownerName: 'John', memberCount: 15, createdAt: new Date() },
        { id: 2, name: 'Tech Ethics', ownerName: 'Sarah', memberCount: 8, createdAt: new Date() }
      ];
    },
    create: async (name, ownerId) => {
      return { id: 3, name, ownerName: 'You', memberCount: 1, createdAt: new Date() };
    }
  },
  debates: {
    getActive: async (groupId) => {
      return [
        {
          id: 1,
          topic: 'Should AI be regulated by governments?',
          startDate: new Date(),
          endDate: new Date(Date.now() + 3600000),
          status: 'Active',
          groupId: 1
        }
      ];
    }
  }
};
