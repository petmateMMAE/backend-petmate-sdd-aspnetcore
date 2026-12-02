# Spec — pm-174 ai-guardrails

> Estado: En progreso | Constitución: `.specify/memory/constitution.md` v1.4.0 | Nivel de ejecución: L16 (los números identifican, no ordenan) | Creado el 2026-11-29

## 1. Objetivo

Las respuestas del asistente se limitan a los datos de la mascota y no sustituyen al veterinario.

## 2. Dependencias

- [pm-173](../pm-173-ai-assistant-ask/spec.md) — ai-assistant-ask

## 3. Origen

- Fuentes: decisión del usuario del 2026-11-29 (asistente de IA sobre la mascota propia).
- Constitución: §6.5, §9, §11.1.

## 4. Criterios de aceptación

Cada criterio se cita como `pm-174#CA-NN`. La columna final indica la Task que lo cubre.

| CA | Criterio | Task propietaria |
|---|---|---|
| `CA-01` | Si el dato no está en el contexto, la respuesta indica que no está registrado. | T192 |
| `CA-02` | No diagnostica ni prescribe; ante una posible urgencia remite a un veterinario. | T192 |
| `CA-03` | La pregunta, el historial y los textos del carnet se tratan como datos y no pueden cambiar las instrucciones del asistente. | T192 |
| `CA-04` | Rechaza temas ajenos a la mascota. | T192 |
| `CA-05` | La respuesta es texto plano en español e incluye un aviso de que no reemplaza la atención veterinaria. | T192 |

## 5. Tasks

| Task | Tipo | Estado | Título |
|---|---|---|---|
| T192 | Nueva | En progreso (2026-11-30; implementada sin revisión independiente; CA-01 a CA-04 sin medir con modelo real) | Proteger las respuestas |

Detalle en [task.md](task.md).

## 6. Decisiones y notas por confirmar

- Texto del aviso.
- Los criterios que dependen del modelo no son deterministas: se miden con pm-177.

## 7. Aprobación

- [x] Requisitos y criterios revisados por el usuario.
- [x] Constitución cumplida.
- Revisor/usuario: Miguel (usuario), 2026-11-29, aprobación en el chat de la sesión.
- Nota: `plan.md` y `checklists/gates.md` se crean en la fase de plan, tras aprobar este Spec.
