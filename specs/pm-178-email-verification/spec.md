# Spec — pm-178 email-verification

> Estado: En progreso | Constitución: `.specify/memory/constitution.md` v1.4.1 | Nivel de ejecución: L7 (los números identifican, no ordenan) | Creado el 2026-12-03

## 1. Objetivo

La cuenta autenticada puede confirmar que su correo es suyo con un código de 6 dígitos enviado por correo, para que la app Android cierre la verificación de correo del registro (Android 002).

## 2. Dependencias

- [pm-088](../pm-088-transactional-email-adapter/spec.md) — envío de correos transaccionales (`IEmailSender`)

## 3. Origen

- Fuentes: decisión del usuario del 2026-12-03 en el chat (crear la verificación de correo en el backend). No bloquea el inicio de sesión: es una confirmación, no una condición de acceso.
- Constitución: §6.5, §7.

## 4. Criterios de aceptación

| CA | Criterio | Task propietaria |
|---|---|---|
| `CA-01` | `POST /api/v1/users/me/resend-verification` envía a la cuenta autenticada un código de 6 dígitos que vence en 1 hora e invalida los anteriores; solo se guarda su hash. | T196 |
| `CA-02` | `POST /api/v1/users/me/verify-email` con el código correcto responde 200 y lo consume; un código incorrecto, vencido, usado o de otra cuenta responde el mismo 400. | T196 |
| `CA-03` | Reenvíos (3) e intentos (5) están limitados por usuario cada 15 minutos con 429 y `Retry-After`. | T196 |
| `CA-04` | Sin token responde 401; la cuenta sale solo del claim `sub`. | T196 |

## 5. Tasks

| Task | Tipo | Estado | Título |
|---|---|---|---|
| T196 | Nueva | En progreso (2026-12-03; implementada sin revisión independiente) | Verificar el correo con un código |

Detalle en [task.md](task.md).

## 6. Notas, limitaciones y decisiones pendientes

- No se persiste una marca «verificado» en el usuario ni se bloquea el inicio de sesión: la respuesta 200 es la confirmación. Añadir la marca sería un cambio de modelo aparte.
- Eliminar la cuenta no borra los códigos pendientes; el índice TTL (1 día) los retira.
- La entrega real a un buzón no se ha comprobado de punta a punta.

## 7. Aprobación

- [x] Requisitos y criterios revisados por el usuario (decisión en el chat, 2026-12-03).
- [x] Constitución cumplida.
