# Spec — pm-170 ai-consent

> Estado: En progreso | Constitución: `.specify/memory/constitution.md` v1.4.0 | Nivel de ejecución: L12 (los números identifican, no ordenan) | Creado el 2026-11-29

## 1. Objetivo

El Usuario decide si los datos de sus mascotas pueden enviarse al proveedor de IA.

## 2. Dependencias

- [pm-029](../pm-029-user-registration/spec.md) — user-registration
- [pm-162](../pm-162-account-delete-user-data/spec.md) — account-delete-user-data

## 3. Origen

- Fuentes: decisión del usuario del 2026-11-29 (asistente de IA sobre la mascota propia).
- Constitución: §6.5, §9, §11.1.

## 4. Criterios de aceptación

Cada criterio se cita como `pm-170#CA-NN`. La columna final indica la Task que lo cubre.

| CA | Criterio | Task propietaria |
|---|---|---|
| `CA-01` | El Usuario autenticado puede aceptar y retirar el consentimiento sobre su propia cuenta. | T188 |
| `CA-02` | El Usuario puede consultar el estado vigente de su consentimiento. | T188 |
| `CA-03` | Sin consentimiento vigente, el asistente responde 403 y no se envía ningún dato al proveedor. | T188 |
| `CA-04` | El consentimiento se borra al eliminar la cuenta. | T188 |

## 5. Tasks

| Task | Tipo | Estado | Título |
|---|---|---|---|
| T188 | Nueva | En progreso (2026-11-30; implementada sin revisión independiente) | Consentimiento para el asistente |

Detalle en [task.md](task.md).

## 6. Decisiones y notas por confirmar

- Rutas propuestas: `GET /api/v1/assistant-consent/get` y `PUT /api/v1/assistant-consent/update`.
- El texto debe informar la posible revisión humana por abuso (Constitución §11.1.3).
- Texto aprobado el 2026-11-30: [consentimiento-asistente.md](../../docs/legal/consentimiento-asistente.md).
- Por definir: versionado del texto (hoy un cambio no pide aceptar de nuevo) y actualización de la política de privacidad externa.

## 7. Aprobación

- [x] Requisitos y criterios revisados por el usuario.
- [x] Constitución cumplida.
- Revisor/usuario: Miguel (usuario), 2026-11-29, aprobación en el chat de la sesión.
- Nota: `plan.md` y `checklists/gates.md` se crean en la fase de plan, tras aprobar este Spec.
