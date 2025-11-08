// Application constants

export const DEBATE_STATUS = {
  UPCOMING: 'Upcoming',
  ACTIVE: 'Active',
  CLOSED: 'Closed',
  EVALUATED: 'Evaluated'
};

export const DEBATE_PHASE = {
  VOTING: 'voting',
  DEBATING: 'debating',
  RESULTS: 'results'
};

export const TURN_STATUS = {
  WAITING: 'waiting',
  ACTIVE: 'active',
  COMPLETED: 'completed',
  SKIPPED: 'skipped'
};

export const TEAM_SIDE = {
  PRO: true,
  CON: false
};

export const WORD_LIMITS = {
  TEAM_TOTAL: 1000,
  DEFAULT_PER_MEMBER: 250
};

export const TIMEOUTS = {
  LEADER_HOURS: 2,
  MEMBER_HOURS: 3,
  TYPING_INDICATOR_MS: 2000
};

export const EVALUATION_WEIGHTS = {
  CONTENT: 0.4,      // 40%
  STRUCTURE: 0.2,    // 20%
  STYLE: 0.2,        // 20%
  TEAMWORK: 0.2      // 20%
};

export const EVALUATION_MAX_SCORES = {
  CONTENT: 400,
  STRUCTURE: 200,
  STYLE: 200,
  TEAMWORK: 200,
  TOTAL: 1000
};

export const MESSAGE_TYPES = {
  USER: 'user',
  SYSTEM: 'system',
  ARGUMENT: 'argument'
};

export const CONNECTION_STATUS = {
  CONNECTED: 'connected',
  DISCONNECTED: 'disconnected',
  RECONNECTING: 'reconnecting'
};
