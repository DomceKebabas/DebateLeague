import { useState, useEffect } from 'react';
import { teamService } from '../services/teamService';

export const useTeam = (debateId, userId) => {
  const [teams, setTeams] = useState([]);
  const [userTeam, setUserTeam] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState(null);

  useEffect(() => {
    if (debateId) {
      loadTeams();
      if (userId) {
        loadUserTeam();
      }
    }
  }, [debateId, userId]);

  const loadTeams = async () => {
    try {
      setLoading(true);
      setError(null);
      const data = await teamService.getDebateTeams(debateId);
      setTeams(data);
    } catch (err) {
      // FIXED: Don't set error for empty teams, just log it
      console.log('No teams found yet:', err.message);
      setTeams([]);
    } finally {
      setLoading(false);
    }
  };

  const loadUserTeam = async () => {
    try {
      const data = await teamService.getUserTeam(debateId);
      setUserTeam(data);
    } catch (err) {
      // FIXED: 404 is expected if user hasn't voted yet or teams not created
      console.log('User team not found yet:', err.message);
      setUserTeam(null);
    }
  };

  const declineLeadership = async (teamId) => {
    try {
      const success = await teamService.declineLeadership(teamId);
      if (success) {
        await loadTeams();
        await loadUserTeam();
      }
      return success;
    } catch (err) {
      setError(err.message);
      return false;
    }
  };

  const updateWordUsage = async (teamMemberId, wordsUsed) => {
    try {
      await teamService.updateWordUsage(teamMemberId, wordsUsed);
      await loadTeams();
      await loadUserTeam();
      return true;
    } catch (err) {
      setError(err.message);
      return false;
    }
  };

  const refresh = async () => {
    await loadTeams();
    if (userId) {
      await loadUserTeam();
    }
  };

  return {
    teams,
    userTeam,
    loading,
    error,
    declineLeadership,
    updateWordUsage,
    refresh
  };
};