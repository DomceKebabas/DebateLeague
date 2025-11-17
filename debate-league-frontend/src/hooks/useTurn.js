import { useState, useEffect } from 'react';
import { turnService } from '../services/turnService';

export const useTurn = (debateId, userId) => {
  const [currentTurn, setCurrentTurn] = useState(null);
  const [turnHistory, setTurnHistory] = useState([]);
  const [isUsersTurn, setIsUsersTurn] = useState(false);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState(null);

  useEffect(() => {
    if (debateId) {
      loadCurrentTurn();
      loadTurnHistory();
      if (userId) {
        checkIsUsersTurn();
      }
    }
  }, [debateId, userId]);

  const loadCurrentTurn = async () => {
    try {
      setLoading(true);
      setError(null);
      const data = await turnService.getCurrentTurn(debateId);
      setCurrentTurn(data);
    } catch (err) {
      // FIXED: 404 is expected if turns not initialized yet
      console.log('No current turn found yet:', err.message);
      setCurrentTurn(null);
    } finally {
      setLoading(false);
    }
  };

  const loadTurnHistory = async () => {
    try {
      const data = await turnService.getTurnHistory(debateId);
      setTurnHistory(data);
    } catch (err) {
      // FIXED: Don't spam errors, just log
      console.log('No turn history yet:', err.message);
      setTurnHistory([]);
    }
  };

  const checkIsUsersTurn = async () => {
    try {
      const result = await turnService.isUsersTurn(debateId);
      setIsUsersTurn(result.isYourTurn);
    } catch (err) {
      // FIXED: Default to false if check fails
      console.log('Could not check turn status:', err.message);
      setIsUsersTurn(false);
    }
  };

  const completeTurn = async () => {
    if (!currentTurn) return false;
    
    try {
      const success = await turnService.completeTurn(currentTurn.id);
      if (success) {
        await loadCurrentTurn();
        await loadTurnHistory();
        await checkIsUsersTurn();
      }
      return success;
    } catch (err) {
      setError(err.message);
      return false;
    }
  };

  return {
    currentTurn,
    turnHistory,
    isUsersTurn,
    loading,
    error,
    completeTurn,
    refresh: () => {
      loadCurrentTurn();
      loadTurnHistory();
      checkIsUsersTurn();
    }
  };
};