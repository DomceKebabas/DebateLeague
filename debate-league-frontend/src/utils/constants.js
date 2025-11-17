export const API_BASE_URL = process.env.REACT_APP_API_URL || 'http://localhost:5000/api';
export const HUB_URL = process.env.REACT_APP_HUB_URL || 'http://localhost:5000/chathub';

export const DEBATE_STATUS = {
  PENDING: 'Pending',
  VOTING: 'Voting',
  IN_PROGRESS: 'InProgress',
  COMPLETED: 'Completed',
  EVALUATED: 'Evaluated'
};

export const TURN_TIMEOUT = {
  LEADER: 2 * 60 * 60 * 1000, // 2 hours in milliseconds
  MEMBER: 3 * 60 * 60 * 1000  // 3 hours in milliseconds
};

export const TEAM_WORD_LIMIT = 1000;

export const COLORS = {
  primary: '#10b981', // green
  primaryDark: '#059669',
  secondary: '#fbbf24', // yellow
  secondaryLight: '#fef3c7',
  background: '#f9fafb',
  text: '#1f2937',
  textLight: '#6b7280',
  border: '#e5e7eb',
  white: '#ffffff',
  error: '#ef4444',
  success: '#10b981'
};
