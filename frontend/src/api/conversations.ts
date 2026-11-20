import { apiClient } from './client';
import type { ConversationSummary, UserLookup } from '../types';

export async function getMyConversations() {
  const { data } = await apiClient.get<ConversationSummary[]>('/api/conversations');
  return data;
}

export async function createConversation(title: string, isDirect: boolean, memberUserIds: string[]) {
  const { data } = await apiClient.post<ConversationSummary>('/api/conversations', {
    title,
    isDirect,
    memberUserIds,
  });
  return data;
}

export async function lookupUserByEmail(email: string) {
  const { data } = await apiClient.get<UserLookup>('/api/users/by-email', { params: { email } });
  return data;
}
