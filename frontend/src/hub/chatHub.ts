import * as signalR from '@microsoft/signalr';
import { apiBaseUrl } from '../api/client';
import { useAuthStore } from '../store/authStore';

// accessTokenFactory is how the SignalR JS client gets the token into the connection —
// internally it appends it as a query string parameter on the handshake requests, which is
// exactly what the backend's JwtBearerEvents.OnMessageReceived is configured to read for
// anything under /hubs (see backend Program.cs — normal headers don't work for WebSockets).
export function createChatConnection(): signalR.HubConnection {
  return new signalR.HubConnectionBuilder()
    .withUrl(`${apiBaseUrl}/hubs/chat`, {
      accessTokenFactory: () => useAuthStore.getState().accessToken ?? '',
    })
    .withAutomaticReconnect()
    .build();
}
