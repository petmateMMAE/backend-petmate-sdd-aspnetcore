# Gates — pm-170 ai-consent

> Marcar PASS solo con evidencia.

## Criterios
- [x] pm-170#CA-01: aceptar y retirar.
- [x] pm-170#CA-02: consultar estado.
- [x] pm-170#CA-03: 403 sin consentimiento (depende de pm-173).
- [x] pm-170#CA-04: borrado con la cuenta.

## Calidad y seguridad
- [x] Spec aprobado.
- [x] Plan aprobado.
- [x] Build Release.
- [x] Unit, Security y Contract.
- [ ] Integration con Atlas de pruebas.
- [ ] SAST, secretos y dependencias.
- [ ] Revisión independiente.

## Evidencia
| Gate | Resultado | Comando/evidencia | Fecha |
|---|---|---|---|
| Plan aprobado | PASS | Aprobación del usuario en el chat | 2026-11-30 |
| pm-170#CA-03 | PASS | `AssistantEndpointsTests.Without_consent_returns_403_and_nothing_reaches_the_model` | 2026-11-30 |
| pm-170#CA-01 | PASS | `Consent_can_be_accepted_and_withdrawn_per_account` | 2026-11-30 |
| pm-170#CA-02 | PASS | `Get_returns_not_accepted_when_nothing_was_saved` | 2026-11-30 |
| pm-170#CA-04 | PASS | `AccountDeletionEndpointsTests y AccountDeletionCoverageTests` | 2026-11-30 |
| Build y suites | PASS | Build Release 0 advertencias; unitarias 361/361, seguridad 206/206, contrato 446/446; integración 12 pasadas y 73 omitidas (sin Mongo ni Redis de pruebas) | 2026-11-30 |
| check-sdd | PASS | `scripts/check-sdd.ps1` en contenedor | 2026-11-30 |

## Revisión y aprobación
- Security reviewer:
- Traceability reviewer:
- Aprobación humana:
- Estado final: Pendiente
