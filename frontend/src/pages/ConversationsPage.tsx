import { useState } from 'react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { Link } from 'react-router-dom';
import { getMyConversations, createConversation, lookupUserByEmail } from '../api/conversations';
import { useAuthStore } from '../store/authStore';

export function ConversationsPage() {
  const queryClient = useQueryClient();
  const logout = useAuthStore((state) => state.logout);
  const displayName = useAuthStore((state) => state.displayName);

  const { data: conversations, isLoading } = useQuery({
    queryKey: ['conversations'],
    queryFn: getMyConversations,
  });

  const [title, setTitle] = useState('');
  const [memberEmail, setMemberEmail] = useState('');
  const [formError, setFormError] = useState<string | null>(null);

  const createMutation = useMutation({
    mutationFn: async () => {
      // The REST API only accepts member *ids*, not emails, so resolve the email to an id
      // first via the lookup endpoint before creating the conversation.
      const member = await lookupUserByEmail(memberEmail);
      return createConversation(title, true, [member.id]);
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['conversations'] });
      setTitle('');
      setMemberEmail('');
      setFormError(null);
    },
    onError: () => setFormError('Could not create conversation — check the email is registered.'),
  });

  return (
    <div className="conversations-page">
      <header>
        <h1>Conversations</h1>
        <div>
          <span>Signed in as {displayName}</span>
          <button onClick={logout}>Log out</button>
        </div>
      </header>

      <form
        onSubmit={(e) => {
          e.preventDefault();
          createMutation.mutate();
        }}
      >
        <input placeholder="Conversation title" value={title} onChange={(e) => setTitle(e.target.value)} required />
        <input
          placeholder="Other person's email"
          type="email"
          value={memberEmail}
          onChange={(e) => setMemberEmail(e.target.value)}
          required
        />
        <button type="submit" disabled={createMutation.isPending}>
          {createMutation.isPending ? 'Creating...' : 'Start conversation'}
        </button>
        {formError && <p className="error">{formError}</p>}
      </form>

      {isLoading && <p>Loading conversations...</p>}
      <ul>
        {conversations?.map((c) => (
          <li key={c.id}>
            <Link to={`/conversations/${c.id}`} state={{ title: c.title }}>
              {c.title} ({c.memberCount} members)
            </Link>
          </li>
        ))}
      </ul>
      {conversations?.length === 0 && <p>No conversations yet — start one above.</p>}
    </div>
  );
}
