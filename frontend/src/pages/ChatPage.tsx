import { useEffect, useRef, useState } from 'react';
import type { FormEvent } from 'react';
import { Link, useLocation, useParams } from 'react-router-dom';
import type { HubConnection } from '@microsoft/signalr';
import { getMessages } from '../api/messages';
import { inviteAssistant, summarizeConversation, suggestReply } from '../api/ai';
import { createChatConnection } from '../hub/chatHub';
import type { ChatMessageDto } from '../types';
import { useAuthStore } from '../store/authStore';

export function ChatPage() {
  const { conversationId } = useParams<{ conversationId: string }>();
  const location = useLocation();
  const title = (location.state as { title?: string } | null)?.title ?? 'Conversation';
  const currentUserId = useAuthStore((state) => state.userId);

  const [messages, setMessages] = useState<ChatMessageDto[]>([]);
  const [draft, setDraft] = useState('');
  const [aiActionError, setAiActionError] = useState<string | null>(null);
  const [isAiBusy, setIsAiBusy] = useState(false);
  const connectionRef = useRef<HubConnection | null>(null);

  useEffect(() => {
    if (!conversationId) return;
    let isMounted = true;
    // Captured in this closure (not the ref) so cleanup can always stop the exact
    // connection this effect run created — see the note below on why the ref alone isn't
    // safe here.
    let connection: HubConnection | undefined;

    async function setup() {
      // Load history over REST first, then open the live connection — this way the chat
      // isn't empty while the SignalR handshake is still in progress.
      const history = await getMessages(conversationId!);
      if (isMounted) setMessages(history);

      connection = createChatConnection();
      connection.on('ReceiveMessage', (message: ChatMessageDto) => {
        if (isMounted) setMessages((prev) => [...prev, message]);
      });
      await connection.start();

      // React 19 StrictMode (dev only) intentionally runs effect setup, then its cleanup,
      // then setup again — to surface exactly this kind of bug. If cleanup already fired
      // while `start()` was still pending, `connectionRef.current` would still be null at
      // that point (we hadn't reached this line yet), so the old code's cleanup silently
      // did nothing, leaving a second, orphaned connection joined to the same group —
      // which is why every message arrived twice. Bail out here instead of joining.
      if (!isMounted) {
        await connection.stop();
        return;
      }

      await connection.invoke('JoinConversation', conversationId);
      connectionRef.current = connection;
    }

    void setup();

    return () => {
      isMounted = false;
      void connection?.stop();
      connectionRef.current = null;
    };
  }, [conversationId]);

  async function handleSend(e: FormEvent) {
    e.preventDefault();
    if (!draft.trim() || !connectionRef.current || !conversationId) return;
    await connectionRef.current.invoke('SendMessage', conversationId, draft);
    setDraft('');
  }

  // These three just call the REST API — the actual new message (the AI's reply) arrives
  // through the already-open SignalR connection's "ReceiveMessage" handler above, exactly
  // like a human-sent message, so there's nothing else to do here on success.
  async function runAiAction(action: (conversationId: string) => Promise<void>) {
    if (!conversationId) return;
    setAiActionError(null);
    setIsAiBusy(true);
    try {
      await action(conversationId);
    } catch (err) {
      const axiosErr = err as { response?: { data?: { message?: string } } };
      setAiActionError(axiosErr.response?.data?.message ?? 'The AI assistant action failed.');
    } finally {
      setIsAiBusy(false);
    }
  }

  return (
    <div className="chat-page">
      <header>
        <Link to="/">← Back</Link>
        <h1>{title}</h1>
      </header>
      <div className="ai-actions">
        <button disabled={isAiBusy} onClick={() => runAiAction(inviteAssistant)}>
          Invite AI Assistant
        </button>
        <button disabled={isAiBusy} onClick={() => runAiAction(summarizeConversation)}>
          {isAiBusy ? 'Thinking...' : 'Summarize'}
        </button>
        <button disabled={isAiBusy} onClick={() => runAiAction(suggestReply)}>
          {isAiBusy ? 'Thinking...' : 'Suggest Reply'}
        </button>
      </div>
      {aiActionError && <p className="error">{aiActionError}</p>}
      <ul className="message-list">
        {messages.map((m) => (
          <li key={m.id} className={m.senderId === currentUserId ? 'mine' : 'theirs'}>
            <strong>{m.senderDisplayName}</strong>: {m.content}
            {m.isFlaggedToxic && <span className="toxic-flag" title="Flagged by the toxicity classifier"> ⚠️ flagged</span>}
          </li>
        ))}
      </ul>
      <form onSubmit={handleSend}>
        <input value={draft} onChange={(e) => setDraft(e.target.value)} placeholder="Type a message..." />
        <button type="submit">Send</button>
      </form>
    </div>
  );
}
