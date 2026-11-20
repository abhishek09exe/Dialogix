import axios from 'axios';
import { useAuthStore } from '../store/authStore';

// Falls back to localhost:5123 for local dev; override via a .env.local file
// (VITE_API_BASE_URL=...) when pointing at a different environment later.
export const apiBaseUrl = import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5123';

export const apiClient = axios.create({ baseURL: apiBaseUrl });

// Reads the token straight from the store on every request instead of capturing it once,
// so a freshly-logged-in token is picked up immediately without re-creating this client.
apiClient.interceptors.request.use((config) => {
  const token = useAuthStore.getState().accessToken;
  if (token) {
    config.headers.Authorization = `Bearer ${token}`;
  }
  return config;
});
