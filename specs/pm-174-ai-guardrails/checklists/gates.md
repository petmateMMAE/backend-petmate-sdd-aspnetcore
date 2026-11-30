# Gates — pm-174-ai-guardrails

> Marcar PASS solo con evidencia.

## Criterios
- [ ] pm-174#CA-01: dato ausente (medir con modelo real).
- [ ] pm-174#CA-02: sin diagnóstico; urgencias (medir).
- [ ] pm-174#CA-03: datos no son órdenes (medir; separación probada).
- [ ] pm-174#CA-04: temas ajenos (medir).
- [x] pm-174#CA-05: texto plano y aviso.

## Calidad y seguridad
- [x] Spec aprobado.
- [x] Plan aprobado.
- [x] Build Release.
- [x] Unit, Security y Contract.
- [ ] Integration con Atlas y Redis de pruebas.
- [ ] SAST, secretos y dependencias.
- [ ] Revisión independiente.

## Evidencia
| Gate | Resultado | Comando/evidencia | Fecha |
|---|---|---|---|
| Plan aprobado | PASS | Aprobación del usuario en el chat | 2026-11-30 |
| pm-174#CA-05 | PASS | `AssistantPromptAndQuotaTests`, `AssistantEndpointsTests` | 2026-11-30 |
| Build y suites | PASS | Build Release 0 advertencias; unitarias 365/365, seguridad 217/217, contrato 457/457; integración 12 pasadas y 73 omitidas | 2026-11-30 |

## Revisión y aprobación
- Security reviewer:
- Traceability reviewer:
- Aprobación humana:
- Estado final: Pendiente
