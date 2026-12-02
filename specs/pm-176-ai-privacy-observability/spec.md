# Spec — pm-176 ai-privacy-observability

> Estado: En progreso | Constitución: `.specify/memory/constitution.md` v1.4.0 | Nivel de ejecución: L16 (los números identifican, no ordenan) | Creado el 2026-11-29

## 1. Objetivo

Observar el asistente sin exponer su contenido.

## 2. Dependencias

- [pm-051](../pm-051-cache-policy-data-classification/spec.md) — cache-policy-data-classification
- [pm-054](../pm-054-structured-logging-pii-safe/spec.md) — structured-logging-pii-safe
- [pm-173](../pm-173-ai-assistant-ask/spec.md) — ai-assistant-ask

## 3. Origen

- Fuentes: decisión del usuario del 2026-11-29 (asistente de IA sobre la mascota propia).
- Constitución: §6.5, §9, §11.1.

## 4. Criterios de aceptación

Cada criterio se cita como `pm-176#CA-NN`. La columna final indica la Task que lo cubre.

| CA | Criterio | Task propietaria |
|---|---|---|
| `CA-01` | Preguntas, respuestas, historial y contexto nunca se registran. | T194 |
| `CA-02` | Se registran tokens, latencia y resultado sin datos personales. | T194 |
| `CA-03` | Las respuestas no se cachean y la política de caché clasifica las rutas nuevas. | T194 |

## 5. Tasks

| Task | Tipo | Estado | Título |
|---|---|---|---|
| T194 | Nueva | En progreso (2026-11-30; implementada sin revisión independiente) | Registros y caché del asistente |

Detalle en [task.md](task.md).

## 6. Decisiones y notas por confirmar

- Ninguna.

## 7. Aprobación

- [x] Requisitos y criterios revisados por el usuario.
- [x] Constitución cumplida.
- Revisor/usuario: Miguel (usuario), 2026-11-29, aprobación en el chat de la sesión.
- Nota: `plan.md` y `checklists/gates.md` se crean en la fase de plan, tras aprobar este Spec.
