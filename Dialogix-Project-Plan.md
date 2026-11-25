# Dialogix — Foundational SDLC Learning Project Plan

A personal, non-portfolio project built to get hands-on exposure to a full SDLC:
coding (frontend + backend + DB), AI/ML, containerization, orchestration, GitOps,
and CI/CD — built solo, one step at a time.

## Context / Constraints

- Prior experience: React (frontend), .NET (backend), MSSQL (database) — these stay as-is.
- New tools to learn via this project: Docker, Kubernetes, ArgoCD (GitOps), CI/CD pipelines, Terraform/Helm (IaC), and an AI/ML component.
- Not intended for portfolio — purely a learning foundation.
- Decisions locked in for this iteration:
  - **Project:** AI-Enhanced Real-Time Chat App
  - **AI approach:** Local LLM via Ollama (free, runs on your machine)
  - **Kubernetes environment:** Local cluster (kind / Docker Desktop Kubernetes)
  - **IaC:** Include Helm charts + Terraform
  - **Pace:** Casual — a few hours a week, no rush

## Project Ideas Considered

1. **AI-Enhanced Real-Time Chat App (chosen)** — React + SignalR (real-time) + .NET Web API + MSSQL, with an AI layer: smart replies/summarization via local LLM, basic semantic search over chat history, and a small ML.NET classifier for toxicity/spam detection (real local ML training, not just API calls).
2. **AI-Assisted Expense/Finance Tracker** — CRUD-heavy app with receipt OCR → AI auto-categorization and spend insights. Simpler, less real-time complexity.
3. **AI-Powered Support Ticket System** — Tickets auto-classified/prioritized by ML/LLM with suggested responses. Good CRUD + workflow practice.

---

## Project Overview — "Dialogix"

A self-hosted chat app where:
- Users create accounts, join/create conversations, chat in real time.
- An AI assistant bot can be invited into a conversation to: summarize the chat, suggest smart replies, and answer questions about chat history (basic RAG).
- A small ML.NET model flags toxic/spam messages locally (hands-on classic ML training, not just LLM API calls).

### Architecture at a Glance

- **Frontend:** React + TypeScript, SignalR client
- **Backend:** ASP.NET Core Web API + SignalR Hub, EF Core → MSSQL
- **Real-time scaling:** Redis as SignalR backplane (enables multiple backend pods)
- **AI:** Ollama (local LLM, e.g. `llama3.2:3b` or `phi3`) called over HTTP from .NET; ML.NET classifier trained offline, loaded into the API
- **Containers:** Docker (multi-stage builds for API & frontend)
- **Orchestration:** Kubernetes (kind or Docker Desktop K8s) via Helm charts
- **IaC:** Terraform (Kubernetes + Helm providers) to provision namespace/releases declaratively
- **GitOps:** ArgoCD watching the Git repo, auto-syncing to the cluster
- **CI/CD:** GitHub Actions — build/test → Docker image → push to GHCR → update manifests → ArgoCD syncs
- **Observability:** Serilog (structured logs), health check endpoints, Prometheus + Grafana (stretch)

---

## Step-by-Step Checklist

### Phase 0 — Planning (SDLC: Requirements & Design)
- [ ] Write a 1-page scope doc: core features (register/login, create conversation, send/receive messages real-time, invite AI bot, message search) vs out-of-scope (file sharing, voice/video, etc.)
- [ ] Draw a simple architecture diagram (boxes: React, API, SignalR Hub, MSSQL, Redis, Ollama, ML.NET model)
- [ ] Create a GitHub repo + GitHub Projects board with issues for each phase below (simulates backlog/sprint practice)
- [ ] Decide branching strategy: trunk-based — short-lived feature branches → PR → main

### Phase 1 — Repo & Local Dev Scaffolding
- [x] Monorepo structure: `/frontend`, `/backend`, `/ml`, `/infra` (k8s+helm+terraform), `/.github/workflows`
- [x] `.gitignore`, `.editorconfig`, root `README.md`
- [x] Set up local tooling: .NET SDK, Node.js, Docker Desktop installed locally (Ollama still pending — needed for Phase 5)

### Phase 2 — Backend Core (.NET + MSSQL)
- [x] Scaffold ASP.NET Core Web API project
- [x] Design schema: `Users`, `Conversations`, `ConversationMembers`, `Messages`
- [x] EF Core + migrations against MSSQL (containerized MSSQL for dev)
- [x] JWT-based auth (register/login — refresh token deferred, not yet implemented)
- [x] CRUD endpoints for conversations/messages
- [x] xUnit tests for services/controllers

### Phase 3 — Real-Time Layer
- [x] Add SignalR Hub for messages (join conversation group, send/receive)
- [x] Add Redis backplane for SignalR (so it works across multiple replicas later)
- [x] Test with 2+ client connections locally (verified both single-instance and cross-instance via a reusable smoke-test tool)

### Phase 4 — Frontend (React)
- [x] React + TypeScript app (Vite), routing, auth pages
- [x] Chat UI: conversation list, message thread, live updates via SignalR client
- [x] State/data: React Query for API calls, Zustand (persisted) for auth/session state
- [x] Basic RTL/Vitest tests for key components (ProtectedRoute, LoginPage)

### Phase 5 — AI/ML Integration
- [x] Run Ollama locally, pull a small model (e.g. `llama3.2:3b`)
- [x] Backend service: call Ollama's REST API for "summarize this conversation" and "suggest a reply"
- [x] Add an "AI assistant" pseudo-user that can be invited to a conversation
- [ ] (Stretch) Basic semantic search: generate embeddings for messages (Ollama supports embedding models too), store as vectors, do cosine-similarity search in-app — skip a separate vector DB initially to keep scope small
- [x] Train a small ML.NET binary classifier (toxic/spam vs normal) on a small public dataset; export model; load into API to tag messages at send-time

### Phase 6 — Testing Pass
- [x] Backend: unit + integration tests (use Testcontainers for MSSQL in CI)
- [x] Frontend: component tests for chat flow
- [x] Manual end-to-end smoke test script (documented steps)

### Phase 7 — Containerization
- [x] Dockerfile for backend (multi-stage build)
- [x] Dockerfile for frontend (build React, serve via nginx)
- [x] `docker-compose.yml` for local dev: api, frontend, mssql, redis, ollama
- [x] Verify full stack runs via `docker compose up`

### Phase 8 — CI (GitHub Actions)
- [x] Workflow: on PR → restore/build/test backend & frontend, lint
- [x] Workflow: on merge to main → build Docker images, tag with commit SHA, push to GHCR
- [ ] (Optional) workflow step to bump image tag in the `/infra` manifests path (sets up GitOps trigger) — deferred to Phase 12, once a Helm chart actually exists to bump

### Phase 9 — Kubernetes Manifests + Helm
- [ ] Write raw K8s manifests first (Deployment, Service, ConfigMap, Secret, Ingress) to understand them
- [ ] Convert into a Helm chart with `values.yaml` for image tags/replicas/env config
- [ ] Separate values files for `dev` (local)

### Phase 10 — Local Cluster Setup
- [ ] Install `kind` or enable Docker Desktop Kubernetes
- [ ] Install an ingress controller (nginx-ingress) and local DNS/hosts entry
- [ ] `helm install` your chart manually first — verify everything comes up (pods, services, ingress reachable)
- [ ] Scale backend replicas to 2+ and confirm Redis-backed SignalR still delivers messages to all clients

### Phase 11 — Terraform (IaC)
- [ ] Use Terraform's `kubernetes` and `helm` providers
- [ ] Define: namespace creation, Helm release of your chart, secrets (via Terraform variables, not committed)
- [ ] `terraform plan` / `apply` replaces your manual `helm install` from Phase 10
- [ ] Store Terraform state locally (or a simple backend) — fine for a solo learning project

### Phase 12 — GitOps with ArgoCD
- [ ] Install ArgoCD into the local cluster
- [ ] Create an ArgoCD `Application` pointing at your repo's `/infra` (Helm chart) path
- [ ] Enable auto-sync; make a small change (e.g., replica count) via Git, watch ArgoCD reconcile automatically
- [ ] Wire CI: after image push, a step updates the image tag in the Helm values and commits — ArgoCD picks it up (classic GitOps loop)

### Phase 13 — Observability & Security Basics
- [ ] Serilog structured logging + `/health` and `/ready` endpoints wired to K8s probes
- [ ] (Stretch) Prometheus + Grafana via Helm for basic metrics/dashboards
- [ ] Secrets via K8s Secrets (not committed); consider Sealed Secrets or SOPS if you want a step further
- [ ] Review JWT config, HTTPS termination at ingress

### Phase 14 — Docs & Wrap-Up
- [ ] Update `README.md`: architecture diagram, how to run locally (docker-compose) and how to run on K8s (Terraform/Helm/ArgoCD)
- [ ] Write a short "runbook": how to deploy a new version end-to-end
- [ ] (Optional later) Explore moving the cluster to a cloud free-tier (AKS) to see the "real" deployment target once the local loop feels solid

---

*This plan is a living document — update checkboxes and notes as you progress through each phase.*
