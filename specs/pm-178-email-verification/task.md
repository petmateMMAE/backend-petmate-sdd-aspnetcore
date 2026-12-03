# Task — pm-178 email-verification

## Dependencias

- Spec: [spec.md](spec.md)
- Specs previos: pm-088

## Tasks

### T196 — Verificar el correo con un código
- **Tipo:** Nueva
- **Estado:** En progreso (2026-12-03; implementada sin revisión independiente)
- **Spec principal:** pm-178
- **Criterios propios:** pm-178#CA-01, pm-178#CA-02, pm-178#CA-03, pm-178#CA-04
- **Verificar:** `EmailVerificationTests` (unitarias) y `EmailVerificationEndpointsTests` (contrato).
- **Fases (sin completar):** [x] Implementación · [x] Pruebas · [ ] Revisión independiente · [x] Documentación · [ ] Aprobación humana
- **No hacer:** bloquear el inicio de sesión por correo sin verificar; guardar el código en claro.

## Definition of Done

- [x] Criterios propios satisfechos con evidencia reproducible.
- [ ] Revisión independiente completada.
- [ ] Aprobación humana registrada.
