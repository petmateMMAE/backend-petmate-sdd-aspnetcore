# Spec — pm-169 ai-provider-feasibility

> Estado: En progreso | Constitución: `.specify/memory/constitution.md` v1.4.0 | Nivel de ejecución: L1 (los números identifican, no ordenan) | Creado el 2026-11-29

## 1. Objetivo

Seleccionar con evidencia un proveedor de modelo de lenguaje que opere a $0 MXN y trate los datos conforme a la Constitución §11.1.

## 2. Dependencias

- [pm-062](../pm-062-cloud-cost-feasibility-study/spec.md) — cloud-cost-feasibility-study

## 3. Origen

- Fuentes: decisión del usuario del 2026-11-29 (asistente de IA sobre la mascota propia).
- Constitución: §6.5, §9, §11.1.

## 4. Criterios de aceptación

Cada criterio se cita como `pm-169#CA-NN`. La columna final indica la Task que lo cubre.

| CA | Criterio | Task propietaria |
|---|---|---|
| `CA-01` | El costo y la cuota se verifican en fuentes oficiales y en la cuenta real, empezando por Azure con Azure for Students. | T187 |
| `CA-02` | La retención y el uso de los datos enviados quedan documentados con su fuente; se descarta todo proveedor o plan que entrene con ellos o permita su revisión por personas fuera de la investigación de abusos (§11.1.3). | T187 |
| `CA-03` | Una prueba en español con mascotas ficticias registra calidad, latencia y tokens por pregunta. | T187 |
| `CA-04` | Un ADR aprobado por el usuario fija proveedor y modelo, o documenta el conflicto de costo; solo se elige un proveedor externo si Azure no resulta viable. | T187 |

## 5. Tasks

| Task | Tipo | Estado | Título |
|---|---|---|---|
| T187 | Nueva | En progreso (2026-11-29; Spec aprobado e inicio autorizado en el chat) | Elegir el proveedor de IA |

Detalle en [task.md](task.md).

## 6. Decisiones y notas por confirmar

- Crear o consultar recursos en Azure requiere autorización expresa.
- El cupo de 10 preguntas diarias por usuario (pm-175) debe contrastarse con la cuota del proveedor.

## 7. Aprobación

- [x] Requisitos y criterios revisados por el usuario.
- [x] Constitución cumplida.
- Revisor/usuario: Miguel (usuario), 2026-11-29, aprobación en el chat de la sesión.
- Nota: `plan.md` y `checklists/gates.md` se crean en la fase de plan, tras aprobar este Spec.
