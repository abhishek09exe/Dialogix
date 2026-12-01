# Terraform needs to know two things before anything else: which "providers" (plugins that
# know how to talk to a specific system — here, a Kubernetes cluster and Helm specifically)
# to download, and roughly which versions are acceptable. This block is itself declarative,
# just like a Kubernetes manifest — Terraform reads it and fetches the matching plugin
# binaries into a local .terraform/ directory (gitignored — it's a download cache, not
# something to commit, exactly like node_modules/ or bin/obj/ elsewhere in this repo).
#
# No `backend` block is configured here — Terraform's default behavior without one is to
# store its "state" (a JSON file tracking exactly what it created and with what settings) as
# a single `terraform.tfstate` file in this same local directory. For a real team project,
# that's a real risk (no locking, no shared visibility, easy to lose) — real backends exist
# specifically to solve that (Terraform Cloud, an S3 bucket, Azure Storage, etc.). For this
# solo learning project, local state is a deliberate, reasonable choice — see
# Dialogix-Project-Plan.md's own Phase 11 checklist, which explicitly calls this out as fine.
terraform {
  required_providers {
    kubernetes = {
      source  = "hashicorp/kubernetes"
      version = "~> 2.31"
    }
    helm = {
      source  = "hashicorp/helm"
      version = "~> 2.14"
    }
  }
}

# Both providers need to know WHICH cluster to talk to and how to authenticate — exactly the
# same information `kubectl`/`helm` already read from ~/.kube/config every time you ran them
# by hand in Phases 9/10. Pointing both providers at that same file/context means Terraform
# is just automating the identical `kubectl`/`helm` CLI actions you were doing manually,
# nothing more exotic than that.
provider "kubernetes" {
  config_path    = pathexpand("~/.kube/config")
  config_context = var.kube_context
}

provider "helm" {
  kubernetes {
    config_path    = pathexpand("~/.kube/config")
    config_context = var.kube_context
  }
}
