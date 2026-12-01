# This resource is Terraform's declarative equivalent of the `00-namespace.yaml` manifest
# from Phase 9 (and of `helm install ... --create-namespace`, which is how the namespace has
# actually been getting created so far). Note it's created as its OWN top-level resource here,
# separate from the Helm release below — Terraform resources form a dependency graph from
# references between them (see `helm_release.dialogix.namespace` below), not from file order,
# so this doesn't need to appear "first" in the file for Terraform to create it first.
resource "kubernetes_namespace" "dialogix" {
  metadata {
    name = "dialogix"
  }
}

# The Terraform equivalent of every `helm install`/`helm upgrade --set ...` command typed by
# hand across Phases 9-10. Everything that was previously a `-f values.yaml -f
# values-dev.yaml --set key=value` command-line invocation becomes a declarative resource
# Terraform can diff and reconcile — `terraform plan` shows exactly what would change
# (a new release, or specific values drifting) before anything is actually touched, the same
# "show me the plan before applying it" idea `kubectl apply --dry-run` or a Helm diff would
# give you, but built into the normal workflow instead of an extra manual step.
resource "helm_release" "dialogix" {
  name      = "dialogix"
  namespace = kubernetes_namespace.dialogix.metadata[0].name

  # A local path, not a chart repository — Terraform treats the chart directory exactly like
  # `helm install dialogix .` did when run from inside infra/helm/dialogix by hand.
  chart = "${path.module}/../helm/dialogix"

  # Reproduces "-f values.yaml -f values-dev.yaml" (later files win on overlapping keys) —
  # this still targets THIS specific sandbox's lightweight subset (ollama/mssql undeployed,
  # mssql reached via the ExternalName workaround) for the exact same memory-ceiling reasons
  # documented in BUILD-LOG.md Phase 9. On a real/normal machine, only values.yaml's defaults
  # would be listed here instead.
  values = [
    file("${path.module}/../helm/dialogix/values.yaml"),
    file("${path.module}/../helm/dialogix/values-dev.yaml"),
  ]

  # Reproduces the individual "--set key=value" flags used by hand in Phase 10, now tracked
  # declaratively instead of retyped from memory every time.
  set {
    name  = "ingress.enabled"
    value = "true"
  }
  set {
    name  = "image.frontend.tag"
    value = "ingress"
  }

  # set_sensitive behaves exactly like set, except Terraform also masks these specific values
  # out of its own plan/apply output — the Terraform-level equivalent of a Kubernetes Secret
  # being base64-encoded rather than printed in plain text.
  set_sensitive {
    name  = "secrets.jwtKey"
    value = var.jwt_key
  }
  set_sensitive {
    name  = "secrets.mssqlSaPassword"
    value = var.mssql_sa_password
  }
}
