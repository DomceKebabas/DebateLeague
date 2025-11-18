import * as signalR from '@microsoft/signalr';

const HUB_URL = process.env.REACT_APP_HUB_URL || 'http://localhost:5024/chathub';

/**
 * Create a SignalR connection with automatic reconnection
 * @param {string} token - JWT token for authentication
 * @returns {HubConnection} - SignalR connection instance
 */
export const createConnection = (token) => {
  const connection = new signalR.HubConnectionBuilder()
    .withUrl(`${HUB_URL}?access_token=${token}`)
    .withAutomaticReconnect()
    .configureLogging(signalR.LogLevel.Information)
    .build();

  connection.onreconnecting((error) => {
    console.log('SignalR reconnecting...', error);
  });

  connection.onreconnected((connectionId) => {
    console.log('SignalR reconnected:', connectionId);
  });

  connection.onclose((error) => {
    console.log('SignalR connection closed:', error);
  });

  return connection;
};

/**
 * Start a SignalR connection
 * @param {HubConnection} connection - SignalR connection instance
 * @returns {Promise<void>}
 */
export const startConnection = async (connection) => {
  try {
    await connection.start();
    console.log('SignalR Connected');
  } catch (error) {
    console.error('SignalR Connection Error:', error);
    throw error;
  }
};

/**
 * Stop a SignalR connection
 * @param {HubConnection} connection - SignalR connection instance
 * @returns {Promise<void>}
 */
export const stopConnection = async (connection) => {
  try {
    await connection.stop();
    console.log('SignalR Disconnected');
  } catch (error) {
    console.error('SignalR Disconnection Error:', error);
  }
};
