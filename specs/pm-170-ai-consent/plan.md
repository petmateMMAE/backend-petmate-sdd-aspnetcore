# Plan — pm-170 ai-consent

> Derivado de [spec.md](spec.md). Fecha: 2026-11-29.

## 1. Contexto
Criterios pm-170#CA-01 a CA-04 (T188). Dependencias: pm-029, pm-162.
**Excepción del usuario (2026-11-29, chat):** se inicia sin proveedor aunque dependencias implementadas siguen sin cierre formal.

## 2. Diseño técnico
Query y Command en `Application/Assistant`, repositorio en Infrastructure y controlador delgado, igual que pm-157.

## 3. Persistencia y servicios
Colección `assistant_consents`: un documento por usuario (`_id` = usuario) con `accepted` y `updatedAtUtc`. Sin documento equivale a no aceptado. Se borra al eliminar la cuenta.

## 4. API y contratos
`GET /api/v1/assistant-consent/get` y `PUT /api/v1/assistant-consent/update` con `{ "accepted": bool }`. `data`: `accepted`, `updatedAtUtc` (nulo si nunca se guardó). Autenticado; límite `USERS_RATE_LIMIT_PER_MINUTE`.

## 5. Paquetes y costo
Sin paquetes ni servicios nuevos.

## 6. Archivos
`Application/Assistant/AssistantConsentUseCases.cs`, `Infrastructure/Persistence/MongoAssistantConsent.cs`, `Api/Controllers/AssistantConsentController.cs`, contratos, registro DI, `AccountEraser`, pruebas, catálogos y matriz de CI.

## 7. Riesgos y decisiones
- CA-03 (403 sin consentimiento) se cumple y prueba con el endpoint de pm-173; T188 no se completa antes.
- Texto aprobado el 2026-11-30 (`docs/legal/consentimiento-asistente.md`). El versionado sigue sin definir: no se guarda versión.

## 8. Verificación
`dotnet build PetMate.sln -c Release` y `dotnet test` de las suites Unit, Security y Contract; `scripts/check-sdd.ps1`.

## 9. Aprobación
- [x] Plan aprobado por el usuario en el chat el 2026-11-30.
