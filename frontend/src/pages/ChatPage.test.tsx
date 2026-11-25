import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { describe, it, expect, vi, beforeEach } from 'vitest';
import { ChatPage } from './ChatPage';
import { useAuthStore } from '../store/authStore';
import * as messagesApi from '../api/messages';
import * as aiApi from '../api/ai';
import * as chatHub from '../hub/chatHub';
import type { ChatMessageDto } from '../types';

vi.mock('../api/messages');
vi.mock('../api/ai');
vi.mock('../hub/chatHub');

const CONVERSATION_ID = 'conv-1';

// A minimal stand-in for @microsoft/signalr's HubConnection: just enough surface area
// (on/start/stop/invoke) for ChatPage to drive, plus a test-only trigger() to simulate the
// server pushing a "ReceiveMessage" event.
function createFakeConnection() {
  const handlers = new Map<string, (...args: unknown[]) => void>();
  return {
    on: vi.fn((event: string, handler: (...args: unknown[]) => void) => handlers.set(event, handler)),
    start: vi.fn().mockResolvedValue(undefined),
    stop: vi.fn().mockResolvedValue(undefined),
    invoke: vi.fn().mockResolvedValue(undefined),
    trigger: (event: string, ...args: unknown[]) => handlers.get(event)?.(...args),
  };
}

function renderChatPage() {
  render(
    <MemoryRouter initialEntries={[`/conversations/${CONVERSATION_ID}`]}>
      <Routes>
        <Route path="/conversations/:conversationId" element={<ChatPage />} />
      </Routes>
    </MemoryRouter>,
  );
}

describe('ChatPage', () => {
  const existingMessage: ChatMessageDto = {
    id: 'm1',
    senderId: 'other-user',
    senderDisplayName: 'Other Person',
    content: 'Hello there',
    sentAt: new Date().toISOString(),
    isFlaggedToxic: false,
  };

  beforeEach(() => {
    vi.clearAllMocks();
    useAuthStore.setState({ accessToken: 'tok', userId: 'me', displayName: 'Me' });
    vi.mocked(messagesApi.getMessages).mockResolvedValue([existingMessage]);
  });

  it('loads message history over REST and renders it', async () => {
    vi.mocked(chatHub.createChatConnection).mockReturnValue(createFakeConnection() as never);

    renderChatPage();

    expect(await screen.findByText(/Hello there/)).toBeInTheDocument();
  });

  it('sends a message via the SignalR connection and clears the input', async () => {
    const connection = createFakeConnection();
    vi.mocked(chatHub.createChatConnection).mockReturnValue(connection as never);

    renderChatPage();
    await screen.findByText(/Hello there/);

    const input = screen.getByPlaceholderText('Type a message...');
    await userEvent.type(input, 'A new message');
    await userEvent.click(screen.getByRole('button', { name: 'Send' }));

    await waitFor(() =>
      expect(connection.invoke).toHaveBeenCalledWith('SendMessage', CONVERSATION_ID, 'A new message'),
    );
    expect(input).toHaveValue('');
  });

  it('renders a message pushed live via the SignalR ReceiveMessage event', async () => {
    const connection = createFakeConnection();
    vi.mocked(chatHub.createChatConnection).mockReturnValue(connection as never);

    renderChatPage();
    await screen.findByText(/Hello there/);

    const liveMessage: ChatMessageDto = {
      id: 'm2',
      senderId: 'other-user',
      senderDisplayName: 'Other Person',
      content: 'Live update!',
      sentAt: new Date().toISOString(),
      isFlaggedToxic: false,
    };
    connection.trigger('ReceiveMessage', liveMessage);

    expect(await screen.findByText(/Live update!/)).toBeInTheDocument();
  });

  it('shows a flagged indicator for messages marked toxic', async () => {
    vi.mocked(messagesApi.getMessages).mockResolvedValue([{ ...existingMessage, isFlaggedToxic: true }]);
    vi.mocked(chatHub.createChatConnection).mockReturnValue(createFakeConnection() as never);

    renderChatPage();

    expect(await screen.findByText(/flagged/)).toBeInTheDocument();
  });

  it('clicking "Invite AI Assistant" calls the invite API for this conversation', async () => {
    vi.mocked(chatHub.createChatConnection).mockReturnValue(createFakeConnection() as never);
    vi.mocked(aiApi.inviteAssistant).mockResolvedValue(undefined);

    renderChatPage();
    await screen.findByText(/Hello there/);

    await userEvent.click(screen.getByRole('button', { name: 'Invite AI Assistant' }));

    await waitFor(() => expect(aiApi.inviteAssistant).toHaveBeenCalledWith(CONVERSATION_ID));
  });

  it('shows the backend error message when an AI action fails', async () => {
    vi.mocked(chatHub.createChatConnection).mockReturnValue(createFakeConnection() as never);
    vi.mocked(aiApi.summarizeConversation).mockRejectedValue({
      response: { data: { message: 'Invite the assistant into this conversation first.' } },
    });

    renderChatPage();
    await screen.findByText(/Hello there/);

    await userEvent.click(screen.getByRole('button', { name: 'Summarize' }));

    expect(await screen.findByText('Invite the assistant into this conversation first.')).toBeInTheDocument();
  });
});
