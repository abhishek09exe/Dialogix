import { apiClient } from './client';

export async function inviteAssistant(conversationId: string) {
  await apiClient.post(`/api/conversations/${conversationId}/assistant`);
}

export async function summarizeConversation(conversationId: string) {
  await apiClient.post(`/api/conversations/${conversationId}/ai/summarize`);
}

export async function suggestReply(conversationId: string) {
  await apiClient.post(`/api/conversations/${conversationId}/ai/suggest-reply`);
}
