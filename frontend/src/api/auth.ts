import { apiClient } from './client';
import type { AuthResponse } from '../types';

export async function register(email: string, displayName: string, password: string) {
  const { data } = await apiClient.post<AuthResponse>('/api/auth/register', {
    email,
    displayName,
    password,
  });
  return data;
}

export async function login(email: string, password: string) {
  const { data } = await apiClient.post<AuthResponse>('/api/auth/login', { email, password });
  return data;
}
