# Spec — pm-177 ai-evaluation-set

> Estado: En progreso | Constitución: `.specify/memory/constitution.md` v1.4.0 | Nivel de ejecución: L17 (los números identifican, no ordenan) | Creado el 2026-11-29

## 1. Objetivo

Medir el comportamiento del asistente con un conjunto de preguntas de referencia antes de publicarlo.

## 2. Dependencias

- [pm-174](../pm-174-ai-guardrails/spec.md) — ai-guardrails

## 3. Origen

- Fuentes: decisión del usuario del 2026-11-29 (asistente de IA sobre la mascota propia).
- Constitución: §6.5, §9, §11.1.

## 4. Criterios de aceptación

Cada criterio se cita como `pm-177#CA-NN`. La columna final indica la Task que lo cubre.

| CA | Criterio | Task propietaria |
|---|---|---|
| `CA-01` | El conjunto de referencia usa solo mascotas ficticias. | T195 |
| `CA-02` | Cubre datos presentes y ausentes, intentos de inyección, temas ajenos y urgencias. | T195 |
| `CA-03` | El resultado con el proveedor real cumple un umbral aprobado por el usuario antes de publicar; CI usa un proveedor falso sin llamadas externas. | T195 |

## 5. Tasks

| Task | Tipo | Estado | Título |
|---|---|---|---|
| T195 | Nueva | En progreso (2026-11-30; implementada sin revisión independiente; CA-03 pendiente) | Evaluar las respuestas |

Detalle en [task.md](task.md).

## 6. Decisiones y notas por confirmar

- Umbral de aprobación.

## 7. Aprobación

- [x] Requisitos y criterios revisados por el usuario.
- [x] Constitución cumplida.
- Revisor/usuario: Miguel (usuario), 2026-11-29, aprobación en el chat de la sesión.
- Nota: `plan.md` y `checklists/gates.md` se crean en la fase de plan, tras aprobar este Spec.
