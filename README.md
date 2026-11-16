# Dialogix

A personal, foundational learning project: an AI-enhanced real-time chat app built to get hands-on,
solo exposure to a full SDLC — coding (React + .NET + MSSQL), AI/ML, Docker, Kubernetes, Helm,
Terraform, ArgoCD (GitOps), and CI/CD.

See [Dialogix-Project-Plan.md](./Dialogix-Project-Plan.md) for the full architecture overview and
phase-by-phase checklist.

## Repository Structure

```
Dialogix/
├── frontend/          # React + TypeScript chat UI
├── backend/           # ASP.NET Core Web API + SignalR Hub
├── ml/                 # ML.NET classifier (training + artifacts)
├── infra/
│   ├── k8s/           # Raw Kubernetes manifests
│   ├── helm/          # Helm chart(s) for the app
│   └── terraform/     # Terraform (Kubernetes/Helm providers) IaC
└── .github/
    └── workflows/     # CI/CD pipelines (GitHub Actions)
```

## Status

🚧 Early scaffolding stage — see the project plan for current phase progress.
