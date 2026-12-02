# Spec — pm-172 ai-pet-context

> Estado: En progreso | Constitución: `.specify/memory/constitution.md` v1.4.0 | Nivel de ejecución: L14 (los números identifican, no ordenan) | Creado el 2026-11-29

## 1. Objetivo

Reunir, a partir de `petId`, la información registrada de una mascota propia en un contexto acotado para el modelo.

## 2. Dependencias

- [pm-042](../pm-042-pet-detail/spec.md) — pet-detail
- [pm-097](../pm-097-vaccine-create-list/spec.md) — vaccine-create-list
- [pm-099](../pm-099-deworming-create-list/spec.md) — deworming-create-list
- [pm-101](../pm-101-weight-create-list/spec.md) — weight-create-list
- [pm-102](../pm-102-allergy-create-list/spec.md) — allergy-create-list
- [pm-132](../pm-132-prescription-items/spec.md) — prescription-items

## 3. Origen

- Fuentes: decisión del usuario del 2026-11-29 (asistente de IA sobre la mascota propia).
- Constitución: §6.5, §9, §11.1.

## 4. Criterios de aceptación

Cada criterio se cita como `pm-172#CA-NN`. La columna final indica la Task que lo cubre.

| CA | Criterio | Task propietaria |
|---|---|---|
| `CA-01` | Solo se arma el contexto de una mascota que pertenece al Usuario del token; todas las lecturas filtran por `petId` y `ownerId`. | T190 |
| `CA-02` | Incluye ficha, vacunas, desparasitaciones, pesos, alergias, consultas y recetas registradas. | T190 |
| `CA-03` | Excluye datos personales del dueño, token y código del QR, claves y URL de fotos, identificadores internos y cédula profesional. | T190 |
| `CA-04` | El contexto tiene un tamaño máximo, prioriza lo reciente e indica cuando se recortó. | T190 |

## 5. Tasks

| Task | Tipo | Estado | Título |
|---|---|---|---|
| T190 | Nueva | En progreso (2026-11-30; implementada sin revisión independiente) | Armar el contexto de la mascota |

Detalle en [task.md](task.md).

## 6. Decisiones y notas por confirmar

- Identificador verificado: en MongoDB la mascota es `_id` (GUID estándar) de la colección `pets` (con prefijo); los registros del carnet la referencian como `petId`; la API usa `petId`.
- Tamaño máximo (según el proveedor de pm-169).
- Si se envía el nombre del negocio que creó un registro.

## 7. Aprobación

- [x] Requisitos y criterios revisados por el usuario.
- [x] Constitución cumplida.
- Revisor/usuario: Miguel (usuario), 2026-11-29, aprobación en el chat de la sesión.
- Nota: `plan.md` y `checklists/gates.md` se crean en la fase de plan, tras aprobar este Spec.
