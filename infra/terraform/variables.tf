# Mirrors the exact same "never commit a real secret, only its shape" philosophy as `.env`
# (Phase 7) and `02-secret.example.yaml` (Phase 9) — these variables have no `default`, and
# `sensitive = true` tells Terraform to mask them out of its own CLI output (`terraform plan`
# won't print the actual value, just `(sensitive value)`) and out of error messages. Real
# values are supplied via a gitignored `terraform.tfvars` file (see
# `terraform.tfvars.example` for the template) — never hardcoded here.
variable "kube_context" {
  description = "kubeconfig context to target — the kind cluster created in Phase 9/10"
  type        = string
  default     = "kind-dialogix"
}

variable "jwt_key" {
  description = "JWT signing key, passed through to the chart's secrets.jwtKey value"
  type        = string
  sensitive   = true
}

variable "mssql_sa_password" {
  description = "SQL Server SA password, passed through to the chart's secrets.mssqlSaPassword value"
  type        = string
  sensitive   = true
}
