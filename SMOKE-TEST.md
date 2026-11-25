# Dialogix — Manual End-to-End Smoke Test

A step-by-step script for manually verifying the whole stack works together after a change.
Complements the automated test suites (`dotnet test`, `npm run test`) — this exercises the
full system (real browser, real DB, real Ollama) the way an actual user would, and is the
same flow used to verify each phase during development.

## Prerequisites

Everything below must be running before you start:

1. **MSSQL + Redis containers:** from the repo root, `docker compose up -d`. Wait for both
   to show `healthy`: `docker compose ps`.
2. **Ollama:** should already be running as a background service after install. Verify with
   `ollama list` — it should show `llama3.2:3b`. If not running, Ollama Desktop starts it
   automatically; if needed, launch the Ollama app.
3. **Backend API:** from `backend/src/Dialogix.Api`, run `dotnet run`. Confirm
   `Now listening on: http://localhost:5123` in the output.
4. **Frontend:** from `frontend/`, run `npm run dev`. Confirm it's serving at
   `http://localhost:5173`.

## Scenario 1 — Register & Login

1. Open `http://localhost:5173/register`.
2. Register a new account (unique email, a display name, password 8+ characters).
3. **Expect:** immediately redirected to `/` (Conversations page), showing "Signed in as
   &lt;your display name&gt;".
4. Click "Log out". **Expect:** redirected to `/login`.
5. Log back in with the same credentials. **Expect:** back on the Conversations page.
6. Try logging in with a wrong password. **Expect:** "Invalid email or password." error shown,
   you stay on the login page.

## Scenario 2 — Create a Conversation

1. Register a **second** account in a different browser (or a private/incognito window, so
   its session doesn't overwrite the first account's login in shared browser storage).
2. Back on the first account, on the Conversations page, enter a title and the second
   account's email, then submit.
3. **Expect:** the new conversation appears in the list immediately, showing "(2 members)".

## Scenario 3 — Real-Time Messaging (Two Users)

1. Open the conversation from Scenario 2 as the first account.
2. In the second browser/window, log in as the second account and open the same
   conversation (`/conversations/<id>`).
3. Send a message as the first account.
4. **Expect:** the message appears immediately on **both** screens — the second account's
   window should update with zero manual refresh.
5. Reply as the second account. **Expect:** same — appears live on both sides.

## Scenario 4 — Toxicity Flagging

1. In either account's chat window, send a deliberately hostile message, e.g.
   "You are so stupid, nobody likes you."
2. **Expect:** the message appears with a `⚠️ flagged` badge next to it (on both windows).
3. Send a normal, friendly message. **Expect:** no badge.

## Scenario 5 — AI Assistant

1. Click "Summarize" or "Suggest Reply" **without** inviting the assistant first.
   **Expect:** an error message appears: "Invite the assistant into this conversation first."
2. Click "Invite AI Assistant". **Expect:** no error (button click succeeds silently).
3. Click "Summarize". **Expect:** after a short delay (local LLM inference — can take up to
   ~30-60 seconds depending on hardware), a new message from "Dialogix Assistant" appears,
   live, on both windows, with a relevant summary of the conversation so far.
4. Click "Suggest Reply". **Expect:** similarly, a contextually relevant suggested reply
   appears from "Dialogix Assistant".

## Scenario 6 — Authorization Boundaries

1. Register a **third** account that is **not** a member of the conversation from Scenario 2.
2. Attempt to navigate directly to that conversation's URL
   (`/conversations/<id>`) while logged in as the third account.
3. **Expect:** the message list fails to load / shows no messages (the API returns `403
   Forbidden` for `GET .../messages` — visible via the browser's network tab if you want to
   confirm the exact status code).
4. Log out entirely (clear the access token) and try calling the API directly, e.g.
   `GET http://localhost:5123/api/conversations` with no `Authorization` header.
   **Expect:** `401 Unauthorized`.

## Cleanup

- Stop the frontend/backend dev processes (Ctrl+C in their terminals).
- `docker compose down` stops the containers (data persists in the named volume for next time;
  add `-v` only if you intentionally want to wipe the database).
