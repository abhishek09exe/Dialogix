// These shapes intentionally mirror the backend's response DTOs exactly (ASP.NET Core
// serializes to camelCase JSON by default, which matches TypeScript convention directly).

export interface AuthResponse {
  accessToken: string;
  expiresAtUtc: string;
  userId: string;
  displayName: string;
}

export interface ConversationSummary {
  id: string;
  title: string;
  isDirect: boolean;
  createdAt: string;
  memberCount: number;
}

export interface ChatMessageDto {
  id: string;
  senderId: string;
  senderDisplayName: string;
  content: string;
  sentAt: string;
  isFlaggedToxic: boolean;
}

export interface UserLookup {
  id: string;
  displayName: string;
  email: string;
}
