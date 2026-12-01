# Outputs are Terraform's way of surfacing useful values after an apply — printed to the
# terminal, and readable by other tooling via `terraform output`. Nothing sensitive is
# exposed here on purpose (the jwt_key/mssql_sa_password variables are marked `sensitive`
# precisely so they'd never casually end up in an output like this).
output "namespace" {
  description = "The Kubernetes namespace the chart was deployed into"
  value       = kubernetes_namespace.dialogix.metadata[0].name
}

output "helm_release_status" {
  description = "Status Terraform observed for the Helm release after apply"
  value       = helm_release.dialogix.status
}
