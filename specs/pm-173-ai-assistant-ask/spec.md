# Spec — pm-173 ai-assistant-ask

> Estado: En progreso | Constitución: `.specify/memory/constitution.md` v1.4.0 | Nivel de ejecución: L15 (los números identifican, no ordenan) | Creado el 2026-11-29

## 1. Objetivo

`POST /api/v1/assistant/ask` responde preguntas sobre una mascota propia usando su información registrada.

## 2. Dependencias

- [pm-170](../pm-170-ai-consent/spec.md) — ai-consent
- [pm-171](../pm-171-ai-provider-adapter/spec.md) — ai-provider-adapter
- [pm-172](../pm-172-ai-pet-context/spec.md) — ai-pet-context

## 3. Origen

- Fuentes: decisión del usuario del 2026-11-29 (asistente de IA sobre la mascota propia).
- Constitución: §6.5, §9, §11.1.

## 4. Criterios de aceptación

Cada criterio se cita como `pm-173#CA-NN`. La columna final indica la Task que lo cubre.

| CA | Criterio | Task propietaria |
|---|---|---|
| `CA-01` | Un Usuario autenticado envía `petId`, `question` e `history` opcional y recibe la respuesta en el wrapper `statusCode/message/data`. | T191 |
| `CA-02` | Una mascota ajena o inexistente produce 404 y no se llama al proveedor. | T191 |
| `CA-03` | La pregunta y el historial tienen longitudes máximas y el historial solo admite los roles usuario y asistente; lo inválido produce 400. | T191 |
| `CA-04` | El endpoint figura en OpenAPI con autenticación y códigos de respuesta. | T191 |
| `CA-05` | Primera versión sin historial en el servidor: no se persisten preguntas, respuestas ni conversaciones. | T191 |

## 5. Tasks

| Task | Tipo | Estado | Título |
|---|---|---|---|
| T191 | Nueva | En progreso (2026-11-30; implementada sin revisión independiente) | Preguntar al asistente |

Detalle en [task.md](task.md).

## 6. Decisiones y notas por confirmar

- `history` son los últimos turnos que conserva la app solo para dar continuidad; confirmar cuántos, o si se omite.
- El endpoint no se publica hasta completar pm-174 a pm-177.

## 7. Aprobación

- [x] Requisitos y criterios revisados por el usuario.
- [x] Constitución cumplida.
- Revisor/usuario: Miguel (usuario), 2026-11-29, aprobación en el chat de la sesión.
- Nota: `plan.md` y `checklists/gates.md` se crean en la fase de plan, tras aprobar este Spec.
