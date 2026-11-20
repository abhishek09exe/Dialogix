import { create } from 'zustand';
import { persist } from 'zustand/middleware';

interface AuthState {
  accessToken: string | null;
  userId: string | null;
  displayName: string | null;
  setAuth: (auth: { accessToken: string; userId: string; displayName: string }) => void;
  logout: () => void;
}

// `persist` writes this slice to localStorage under the given key, so a page refresh
// restores the session instead of forcing a re-login every time.
export const useAuthStore = create<AuthState>()(
  persist(
    (set) => ({
      accessToken: null,
      userId: null,
      displayName: null,
      setAuth: ({ accessToken, userId, displayName }) => set({ accessToken, userId, displayName }),
      logout: () => set({ accessToken: null, userId: null, displayName: null }),
    }),
    { name: 'dialogix-auth' },
  ),
);
