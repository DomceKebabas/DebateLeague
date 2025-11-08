import { useState, useEffect } from 'react';
import { api } from '../services/api';

export const useDebate = (debateId) => {
  const [debate, setDebate] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState(null);

  useEffect(() => {
    if (debateId) {
      loadDebate();
    }
  }, [debateId]);

  const loadDebate = async () => {
    try {
      setLoading(true);
      setError(null);
      const data = await api.debates.getById(debateId);
      setDebate(data);
    } catch (err) {
      setError(err.message);
    } finally {
      setLoading(false);
    }
  };

  const vote = async (isPro) => {
    try {
      await api.debates.vote(debateId, isPro);
      await loadDebate();
      return true;
    } catch (err) {
      setError(err.message);
      return false;
    }
  };

  return {
    debate,
    loading,
    error,
    vote,
    refresh: loadDebate
  };
};
