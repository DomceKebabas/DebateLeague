import React, { createContext, useContext, useEffect, useState, useCallback } from 'react';
import { createConnection, startConnection, stopConnection } from '../services/signalRService';
import { useQueryClient } from '@tanstack/react-query';
import { useAuth } from './AuthContext';

const SignalRContext = createContext(null);

export const useSignalR = () => {
  const context = useContext(SignalRContext);
  if (!context) {
    throw new Error('useSignalR must be used within a SignalRProvider');
  }
  return context;
};

export const SignalRProvider = ({ children }) => {
  const { token, isAuthenticated } = useAuth();
  const [connection, setConnection] = useState(null);
  const [isConnected, setIsConnected] = useState(false);
  const queryClient = useQueryClient();

  // Server pushes turn into cache invalidations: a finished debate changes its result, the
  // evaluations and every leaderboard.
  useEffect(() => {
    if (!connection) return undefined;
    const onDebateEvaluated = (debateId) => {
      queryClient.invalidateQueries({ queryKey: ['debate', debateId] });
      queryClient.invalidateQueries({ queryKey: ['leaderboard'] });
      queryClient.invalidateQueries({ queryKey: ['userStats'] });
    };
    connection.on('DebateEvaluated', onDebateEvaluated);
    return () => connection.off('DebateEvaluated', onDebateEvaluated);
  }, [connection, queryClient]);

  useEffect(() => {
    if (isAuthenticated && token) {
      const newConnection = createConnection(token);

      startConnection(newConnection)
        .then(() => {
          setConnection(newConnection);
          setIsConnected(true);
        })
        .catch((error) => {
          console.error('Failed to start SignalR connection:', error);
        });

      return () => {
        if (newConnection) {
          stopConnection(newConnection);
        }
      };
    } else {
      if (connection) {
        stopConnection(connection);
        setConnection(null);
        setIsConnected(false);
      }
    }
  }, [isAuthenticated, token]);

  const joinGroup = useCallback(
    async (groupId) => {
      if (connection && isConnected) {
        try {
          await connection.invoke('JoinGroup', groupId);
          console.log(`Joined group ${groupId}`);
        } catch (error) {
          console.error('Failed to join group:', error);
        }
      }
    },
    [connection, isConnected]
  );

  const sendMessage = useCallback(
    async (groupId, message) => {
      if (connection && isConnected) {
        try {
          await connection.invoke('SendMessageToGroup', groupId, message);
        } catch (error) {
          console.error('Failed to send message:', error);
        }
      }
    },
    [connection, isConnected]
  );

  const value = {
    connection,
    isConnected,
    joinGroup,
    sendMessage,
  };

  return <SignalRContext.Provider value={value}>{children}</SignalRContext.Provider>;
};
