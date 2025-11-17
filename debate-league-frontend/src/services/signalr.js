import * as signalR from '@microsoft/signalr';
import { HUB_URL } from '../utils/constants';

class SignalRService {
  constructor() {
    this.connection = null;
    this.listeners = new Map();
  }

  async connect(token) {
    if (this.connection?.state === signalR.HubConnectionState.Connected) {
      return;
    }

    this.connection = new signalR.HubConnectionBuilder()
      .withUrl(HUB_URL, {
        accessTokenFactory: () => token,
        skipNegotiation: true,
        transport: signalR.HttpTransportType.WebSockets
      })
      .withAutomaticReconnect()
      .configureLogging(signalR.LogLevel.Information)
      .build();

    // Set up event handlers
    this.connection.onreconnecting(() => {
      console.log('SignalR reconnecting...');
    });

    this.connection.onreconnected(() => {
      console.log('SignalR reconnected');
    });

    this.connection.onclose(() => {
      console.log('SignalR connection closed');
    });

    try {
      await this.connection.start();
      console.log('SignalR connected');

      // Re-register all listeners
      this.listeners.forEach((callback, event) => {
        this.connection.on(event, callback);
      });
    } catch (error) {
      console.error('SignalR connection error:', error);
      throw error;
    }
  }

  async disconnect() {
    if (this.connection) {
      await this.connection.stop();
      this.connection = null;
      this.listeners.clear();
    }
  }

  on(event, callback) {
    if (this.connection) {
      this.connection.on(event, callback);
      this.listeners.set(event, callback);
    }
  }

  off(event) {
    if (this.connection) {
      this.connection.off(event);
      this.listeners.delete(event);
    }
  }

  async invoke(method, ...args) {
    if (!this.connection || this.connection.state !== signalR.HubConnectionState.Connected) {
      throw new Error('SignalR connection not established');
    }
    return await this.connection.invoke(method, ...args);
  }

  // Debate-specific methods
  async joinDebate(debateId) {
    return await this.invoke('JoinDebate', debateId);
  }

  async leaveDebate(debateId) {
    return await this.invoke('LeaveDebate', debateId);
  }

  async sendMessage(debateId, message) {
    return await this.invoke('SendMessage', debateId, message);
  }

  async submitArgument(debateId, argumentData) {
    return await this.invoke('SubmitArgument', debateId, argumentData);
  }

  // Event listeners
  onDebateUpdate(callback) {
    this.on('DebateUpdated', callback);
  }

  onNewArgument(callback) {
    this.on('ArgumentSubmitted', callback);
  }

  onTurnChanged(callback) {
    this.on('TurnChanged', callback);
  }

  onTeamCreated(callback) {
    this.on('TeamsCreated', callback);
  }

  onDebateCompleted(callback) {
    this.on('DebateCompleted', callback);
  }

  onUserJoined(callback) {
    this.on('UserJoined', callback);
  }

  onUserLeft(callback) {
    this.on('UserLeft', callback);
  }

  onMessageReceived(callback) {
    this.on('MessageReceived', callback);
  }

  onUserConnected(callback) {
    this.on('userConnected', callback);
  }

  onUserDisconnected(callback) {
    this.on('userDisconnected', callback);
  }
}

export const signalRService = new SignalRService();
export default signalRService;
