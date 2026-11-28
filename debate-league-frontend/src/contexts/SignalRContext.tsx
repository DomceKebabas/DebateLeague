import { createContext, useContext, useEffect, useRef, useState, useCallback } from 'react';
import type { ReactNode } from 'react';
import type { HubConnection } from '@microsoft/signalr';
import { createConnection, startConnection, stopConnection } from '../services/signalRService';
import { useQueryClient } from '@tanstack/react-query';
import { useAuth } from './AuthContext';
import type { ConnectionStatus } from './connectionStatus';

interface SignalRContextValue {
  connection: HubConnection | null;
  isConnected: boolean;
  status: ConnectionStatus;
  joinGroup: (groupId: number) => Promise<void>;
  sendMessage: (groupId: number, message: string) => Promise<void>;
}

const SignalRContext = createContext<SignalRContextValue | null>(null);

export const useSignalR = () => {
  const context = useContext(SignalRContext);
  if (!context) {
    throw new Error('useSignalR must be used within a SignalRProvider');
  }
  return context;
};

export const SignalRProvider = ({ children }: { children: ReactNode }) => {
  const { token, isAuthenticated } = useAuth();
  const [connection, setConnection] = useState<HubConnection | null>(null);
  const [status, setStatus] = useState<ConnectionStatus>('connecting');
  const isConnected = status === 'connected';
  const queryClient = useQueryClient();
  // Groups this client joined; the server forgets them when the connection drops, so rejoin them.
  const joinedGroups = useRef(new Set<number>());

  // Server pushes turn into cache invalidations: a finished debate changes its result, the
  // evaluations and every leaderboard.
  useEffect(() => {
    if (!connection) return undefined;
    const onDebateEvaluated = (debateId: number) => {
      queryClient.invalidateQueries({ queryKey: ['debate', debateId] });
      queryClient.invalidateQueries({ queryKey: ['activeDebate'] });
      queryClient.invalidateQueries({ queryKey: ['leaderboard'] });
      queryClient.invalidateQueries({ queryKey: ['userStats'] });
    };
    connection.on('DebateEvaluated', onDebateEvaluated);
    return () => connection.off('DebateEvaluated', onDebateEvaluated);
  }, [connection, queryClient]);

  useEffect(() => {
    if (!isAuthenticated || !token) {
      setConnection(null);
      setStatus('disconnected');
      joinedGroups.current.clear();
      return undefined;
    }

    const newConnection = createConnection(token);
    let cancelled = false;
    setStatus('connecting');

    newConnection.onreconnecting(() => setStatus('reconnecting'));
    newConnection.onreconnected(async () => {
      await Promise.all(
        [...joinedGroups.current].map((groupId) =>
          newConnection
            .invoke('JoinGroup', groupId)
            .catch((error: unknown) => console.error('Failed to rejoin group:', error))
        )
      );
      setStatus('connected');
      // Pushes sent while the connection was down are lost, so reload what is on screen.
      queryClient.invalidateQueries();
    });
    newConnection.onclose(() => setStatus('disconnected'));

    startConnection(newConnection)
      .then(() => {
        if (cancelled) return;
        setConnection(newConnection);
        setStatus('connected');
      })
      .catch((error) => {
        if (!cancelled) setStatus('disconnected');
        console.error('Failed to start SignalR connection:', error);
      });

    return () => {
      cancelled = true;
      stopConnection(newConnection);
    };
  }, [isAuthenticated, token, queryClient]);

  const joinGroup = useCallback(
    async (groupId: number) => {
      if (connection && isConnected) {
        try {
          joinedGroups.current.add(groupId);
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
    async (groupId: number, message: string) => {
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

  const value: SignalRContextValue = {
    connection,
    isConnected,
    status,
    joinGroup,
    sendMessage,
  };

  return <SignalRContext.Provider value={value}>{children}</SignalRContext.Provider>;
};
