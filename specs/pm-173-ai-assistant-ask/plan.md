# Plan — pm-173-ai-assistant-ask

> Derivado de [spec.md](spec.md). Fecha: 2026-11-30.

## 1. Contexto
Criterios de T191. **Excepción del usuario (2026-11-30, chat):** se avanza sin terminar pm-169; el modelo se sustituye por uno falso en pruebas.

## 2. Diseño técnico
`AskAssistantCommand` con validador y handler; controlador delgado. Orden: habilitado, consentimiento, mascota, cupo, modelo.

## 3. Persistencia, servicios y API
Sin persistencia. `POST /api/v1/assistant/ask`; ver `docs/api/endpoints.md`.

## 4. Paquetes y costo
Sin paquetes ni recursos nuevos.

## 5. Archivos
`Application/Assistant/AskAssistant.cs`, `Api/Controllers/AssistantController.cs`, contratos, catálogos, matriz de CI.

## 6. Riesgos y decisiones
- Provisionales: pregunta 500, historial 6 turnos de 1.000 caracteres, respuesta 1.000.
- No publicar activo hasta completar pm-169 y pm-177.

## 7. Verificación
Build Release y suites Unit, Security y Contract; `scripts/check-sdd.ps1`.

## 8. Aprobación
- [x] Plan aprobado por el usuario en el chat el 2026-11-30.
