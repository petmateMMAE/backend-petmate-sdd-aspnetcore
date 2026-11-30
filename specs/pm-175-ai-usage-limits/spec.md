# Spec — pm-175 ai-usage-limits

> Estado: En progreso | Constitución: `.specify/memory/constitution.md` v1.4.0 | Nivel de ejecución: L16 (los números identifican, no ordenan) | Creado el 2026-11-29

## 1. Objetivo

Acotar el uso del asistente por usuario y en total para no exceder la cuota a $0.

## 2. Dependencias

- [pm-036](../pm-036-rate-limiting/spec.md) — rate-limiting
- [pm-173](../pm-173-ai-assistant-ask/spec.md) — ai-assistant-ask

## 3. Origen

- Fuentes: decisión del usuario del 2026-11-29 (asistente de IA sobre la mascota propia).
- Constitución: §6.5, §9, §11.1.

## 4. Criterios de aceptación

Cada criterio se cita como `pm-175#CA-NN`. La columna final indica la Task que lo cubre.

| CA | Criterio | Task propietaria |
|---|---|---|
| `CA-01` | Cada usuario dispone de 10 preguntas diarias; la siguiente produce 429. | T193 |
| `CA-02` | Un presupuesto diario global impide superar la cuota del proveedor. | T193 |
| `CA-03` | Los contadores se comparten entre las instancias de la API. | T193 |
| `CA-04` | Si no se puede comprobar el límite, no se llama al proveedor. | T193 |

## 5. Tasks

| Task | Tipo | Estado | Título |
|---|---|---|---|
| T193 | Nueva | En progreso (2026-11-30; implementada sin revisión independiente) | Limitar el uso |

Detalle en [task.md](task.md).

## 6. Decisiones y notas por confirmar

- Hora de reinicio (propuesta: medianoche de America/Mexico_City).
- Valor del presupuesto global (según pm-169).
- Si una llamada fallida consume cupo.

## 7. Aprobación

- [x] Requisitos y criterios revisados por el usuario.
- [x] Constitución cumplida.
- Revisor/usuario: Miguel (usuario), 2026-11-29, aprobación en el chat de la sesión.
- Nota: `plan.md` y `checklists/gates.md` se crean en la fase de plan, tras aprobar este Spec.
