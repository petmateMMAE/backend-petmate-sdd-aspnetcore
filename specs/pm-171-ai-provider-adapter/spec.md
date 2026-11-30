# Spec — pm-171 ai-provider-adapter

> Estado: En progreso | Constitución: `.specify/memory/constitution.md` v1.4.0 | Nivel de ejecución: L6 (los números identifican, no ordenan) | Creado el 2026-11-29

## 1. Objetivo

Application dispone de un puerto para pedir respuestas a un modelo, implementado en Infrastructure para el proveedor elegido.

## 2. Dependencias

- [pm-010](../pm-010-global-exception-handling/spec.md) — global-exception-handling
- [pm-068](../pm-068-cloud-secrets-configuration/spec.md) — cloud-secrets-configuration
- [pm-169](../pm-169-ai-provider-feasibility/spec.md) — ai-provider-feasibility

## 3. Origen

- Fuentes: decisión del usuario del 2026-11-29 (asistente de IA sobre la mascota propia).
- Constitución: §6.5, §9, §11.1.

## 4. Criterios de aceptación

Cada criterio se cita como `pm-171#CA-NN`. La columna final indica la Task que lo cubre.

| CA | Criterio | Task propietaria |
|---|---|---|
| `CA-01` | El puerto vive en Application y el adaptador en Infrastructure, sin dependencias del proveedor en Domain ni Application. | T189 |
| `CA-02` | La clave del proveedor se obtiene solo del entorno y no aparece en logs, respuestas ni repositorio. | T189 |
| `CA-03` | Timeout, error o cuota agotada del proveedor producen 503 con mensaje en español y sin detalles internos. | T189 |
| `CA-04` | Un interruptor de configuración deshabilita la función; deshabilitada, no se llama al proveedor. | T189 |

## 5. Tasks

| Task | Tipo | Estado | Título |
|---|---|---|---|
| T189 | Nueva | En progreso (2026-11-30; implementada sin revisión independiente; falta confirmar con el proveedor de pm-169) | Conectar con el modelo |

Detalle en [task.md](task.md).

## 6. Decisiones y notas por confirmar

- Cualquier paquete nuevo requiere la verificación de licencia y costo; la propuesta es `HttpClient` sin paquetes.

## 7. Aprobación

- [x] Requisitos y criterios revisados por el usuario.
- [x] Constitución cumplida.
- Revisor/usuario: Miguel (usuario), 2026-11-29, aprobación en el chat de la sesión.
- Nota: `plan.md` y `checklists/gates.md` se crean en la fase de plan, tras aprobar este Spec.
