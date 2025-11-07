import * as signalR from '@microsoft/signalr';

class SignalRService {
  constructor() {
    this.connection = null;
    this.currentGroupId = null;
    this.listeners = {
      onMessage: [],
      onUserJoined: [],
      onUserLeft: [],
      onNewArgument: [],
      onNewVote: [],
      onTyping: [],
      onDebateResults: []
    };
  }

  async connect(token) {
    if (this.connection?.state === signalR.HubConnectionState.Connected) {
      return;
    }

    this.connection = new signalR.HubConnectionBuilder()
      .withUrl('http://localhost:5024/chathub', {
        accessTokenFactory: () => token,
        skipNegotiation: true,
        transport: signalR.HttpTransportType.WebSockets
      })
      .withAutomaticReconnect({
        nextRetryDelayInMilliseconds: retryContext => {
          if (retryContext.elapsedMilliseconds < 60000) {
            return Math.random() * 10000;
          } else {
            return null;
          }
        }
      })
      .configureLogging(signalR.LogLevel.Information)
      .build();

    // Set up event handlers - match backend hub method names exactly
    this.connection.on('ReceiveMessage', (message) => {
      console.log('ReceiveMessage:', message);
      this.listeners.onMessage.forEach(callback => callback(message));
    });

    this.connection.on('UserJoinedGroup', (username, groupId) => {
      console.log('UserJoinedGroup:', username, groupId);
      this.listeners.onUserJoined.forEach(callback => callback(username, groupId));
    });

    this.connection.on('UserLeftGroup', (username, groupId) => {
      console.log('UserLeftGroup:', username, groupId);
      this.listeners.onUserLeft.forEach(callback => callback(username, groupId));
    });

    this.connection.on('NewArgument', (debateId, argument) => {
      console.log('NewArgument:', debateId, argument);
      this.listeners.onNewArgument.forEach(callback => callback(debateId, argument));
    });

    this.connection.on('NewVote', (debateId, username, isPro) => {
      console.log('NewVote:', debateId, username, isPro);
      this.listeners.onNewVote.forEach(callback => callback(debateId, username, isPro));
    });

    this.connection.on('UserTyping', (username, isTyping) => {
      console.log('UserTyping:', username, isTyping);
      this.listeners.onTyping.forEach(callback => callback(username, isTyping));
    });

    this.connection.on('DebateResults', (debateId, results) => {
      console.log('DebateResults:', debateId, results);
      this.listeners.onDebateResults.forEach(callback => callback(debateId, results));
    });

    // Handle connection lifecycle
    this.connection.onreconnecting(() => {
      console.log('SignalR reconnecting...');
    });

    this.connection.onreconnected(async () => {
      console.log('SignalR reconnected');
      if (this.currentGroupId) {
        try {
          await this.joinGroup(this.currentGroupId);
        } catch (err) {
          console.error('Failed to rejoin group:', err);
        }
      }
    });

    this.connection.onclose(() => {
      console.log('SignalR connection closed');
    });

    try {
      await this.connection.start();
      console.log('SignalR Connected, state:', this.connection.state);
    } catch (err) {
      console.error('SignalR Connection Error:', err);
      throw err;
    }
  }

  async disconnect() {
    if (this.connection) {
      if (this.currentGroupId) {
        try {
          await this.leaveGroup(this.currentGroupId);
        } catch (err) {
          console.error('Error leaving group:', err);
        }
      }
      await this.connection.stop();
      this.connection = null;
      this.currentGroupId = null;
    }
  }

  async joinGroup(groupId) {
    if (!this.connection) {
      throw new Error('Connection not initialized');
    }
    
    if (this.connection.state !== signalR.HubConnectionState.Connected) {
      throw new Error(`Not connected to SignalR hub. State: ${this.connection.state}`);
    }
    
    // Leave previous group if exists
    if (this.currentGroupId && this.currentGroupId !== groupId) {
      await this.leaveGroup(this.currentGroupId);
    }
    
    console.log('Joining group:', groupId);
    await this.connection.invoke('JoinGroup', groupId);
    this.currentGroupId = groupId;
  }

  async leaveGroup(groupId) {
    if (!this.connection || this.connection.state !== signalR.HubConnectionState.Connected) {
      return;
    }
    
    console.log('Leaving group:', groupId);
    await this.connection.invoke('LeaveGroup', groupId);
    if (this.currentGroupId === groupId) {
      this.currentGroupId = null;
    }
  }

  async sendMessage(groupId, message) {
    if (!this.connection || this.connection.state !== signalR.HubConnectionState.Connected) {
      throw new Error('Not connected to SignalR hub');
    }
    
    await this.connection.invoke('SendMessageToGroup', groupId, message);
  }

  async notifyTyping(groupId, isTyping) {
    if (!this.connection || this.connection.state !== signalR.HubConnectionState.Connected) {
      return;
    }
    
    try {
      await this.connection.invoke('NotifyTyping', groupId, isTyping);
    } catch (err) {
      console.error('NotifyTyping error:', err);
    }
  }

  async notifyNewArgument(groupId, debateId, argument) {
    if (!this.connection || this.connection.state !== signalR.HubConnectionState.Connected) {
      return;
    }
    
    try {
      await this.connection.invoke('NotifyNewArgument', groupId, debateId, argument);
    } catch (err) {
      console.error('NotifyNewArgument error:', err);
    }
  }

  async notifyNewVote(groupId, debateId, isPro) {
    if (!this.connection || this.connection.state !== signalR.HubConnectionState.Connected) {
      return;
    }
    
    try {
      await this.connection.invoke('NotifyNewVote', groupId, debateId, isPro);
    } catch (err) {
      console.error('NotifyNewVote error:', err);
    }
  }

  // Event listener registration
  onMessage(callback) {
    this.listeners.onMessage.push(callback);
    return () => {
      this.listeners.onMessage = this.listeners.onMessage.filter(cb => cb !== callback);
    };
  }

  onUserJoined(callback) {
    this.listeners.onUserJoined.push(callback);
    return () => {
      this.listeners.onUserJoined = this.listeners.onUserJoined.filter(cb => cb !== callback);
    };
  }

  onUserLeft(callback) {
    this.listeners.onUserLeft.push(callback);
    return () => {
      this.listeners.onUserLeft = this.listeners.onUserLeft.filter(cb => cb !== callback);
    };
  }

  onNewArgument(callback) {
    this.listeners.onNewArgument.push(callback);
    return () => {
      this.listeners.onNewArgument = this.listeners.onNewArgument.filter(cb => cb !== callback);
    };
  }

  onNewVote(callback) {
    this.listeners.onNewVote.push(callback);
    return () => {
      this.listeners.onNewVote = this.listeners.onNewVote.filter(cb => cb !== callback);
    };
  }

  onTyping(callback) {
    this.listeners.onTyping.push(callback);
    return () => {
      this.listeners.onTyping = this.listeners.onTyping.filter(cb => cb !== callback);
    };
  }

  onDebateResults(callback) {
    this.listeners.onDebateResults.push(callback);
    return () => {
      this.listeners.onDebateResults = this.listeners.onDebateResults.filter(cb => cb !== callback);
    };
  }

  isConnected() {
    return this.connection?.state === signalR.HubConnectionState.Connected;
  }
}

export const signalRService = new SignalRService();