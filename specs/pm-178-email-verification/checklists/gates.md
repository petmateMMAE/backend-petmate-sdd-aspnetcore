# Gates — pm-178-email-verification

> Implementación del 2026-12-03, sin revisión independiente.

## Cobertura de criterios
| CA | Evidencia |
|---|---|
| CA-01 | `EmailVerificationTests.The_emailed_code_verifies_once_and_only_its_hash_is_stored` |
| CA-02 | `EmailVerificationTests` (código erróneo, nuevo código, vencido, de otra cuenta) y contrato `A_malformed_or_wrong_code_returns_400` |
| CA-03 | `EmailVerificationTests.Verification_attempts_and_resends_are_limited_per_user` |
| CA-04 | Contrato `Verification_endpoints_require_authentication` |

## Limitaciones
- Entrega real a un buzón sin comprobar; sin marca «verificado» persistida.
