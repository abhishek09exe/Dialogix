import { apiClient } from './client';
import type { ChatMessageDto } from '../types';

export async function getMessages(conversationId: string) {
  const { data } = await apiClient.get<ChatMessageDto[]>(`/api/conversations/${conversationId}/messages`);
  return data;
}
