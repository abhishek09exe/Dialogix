{{/*
A reusable snippet (not a standalone manifest by itself) — Helm templates can `{{ include }}`
this block instead of repeating the same labels in every single template file. This is the
templating equivalent of the DRY principle: change the label scheme once here, and every
object across the whole chart picks it up.
*/}}
{{- define "dialogix.labels" -}}
app.kubernetes.io/name: {{ .Chart.Name }}
app.kubernetes.io/instance: {{ .Release.Name }}
app.kubernetes.io/managed-by: {{ .Release.Service }}
helm.sh/chart: {{ .Chart.Name }}-{{ .Chart.Version }}
{{- end -}}
