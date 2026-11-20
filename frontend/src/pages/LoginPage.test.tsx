import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { describe, it, expect, vi, beforeEach } from 'vitest';
import { LoginPage } from './LoginPage';
import { useAuthStore } from '../store/authStore';
import * as authApi from '../api/auth';

vi.mock('../api/auth');

describe('LoginPage', () => {
  beforeEach(() => {
    useAuthStore.setState({ accessToken: null, userId: null, displayName: null });
    vi.clearAllMocks();
  });

  it('logs in successfully, stores the auth info, and navigates home', async () => {
    vi.mocked(authApi.login).mockResolvedValue({
      accessToken: 'tok123',
      expiresAtUtc: new Date().toISOString(),
      userId: 'u1',
      displayName: 'Learner One',
    });

    render(
      <MemoryRouter initialEntries={['/login']}>
        <Routes>
          <Route path="/login" element={<LoginPage />} />
          <Route path="/" element={<div>Home Page</div>} />
        </Routes>
      </MemoryRouter>,
    );

    await userEvent.type(screen.getByLabelText(/email/i), 'learner@dialogix.local');
    await userEvent.type(screen.getByLabelText(/password/i), 'TestPass123!');
    await userEvent.click(screen.getByRole('button', { name: /log in/i }));

    await waitFor(() => expect(useAuthStore.getState().accessToken).toBe('tok123'));
    expect(screen.getByText('Home Page')).toBeInTheDocument();
  });

  it('shows an error message when login fails instead of navigating', async () => {
    vi.mocked(authApi.login).mockRejectedValue(new Error('unauthorized'));

    render(
      <MemoryRouter initialEntries={['/login']}>
        <Routes>
          <Route path="/login" element={<LoginPage />} />
          <Route path="/" element={<div>Home Page</div>} />
        </Routes>
      </MemoryRouter>,
    );

    await userEvent.type(screen.getByLabelText(/email/i), 'learner@dialogix.local');
    await userEvent.type(screen.getByLabelText(/password/i), 'wrong');
    await userEvent.click(screen.getByRole('button', { name: /log in/i }));

    expect(await screen.findByText(/invalid email or password/i)).toBeInTheDocument();
    expect(screen.queryByText('Home Page')).not.toBeInTheDocument();
  });
});
