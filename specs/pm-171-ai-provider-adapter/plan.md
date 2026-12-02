# Plan — pm-171-ai-provider-adapter

> Derivado de [spec.md](spec.md). Fecha: 2026-11-30.

## 1. Contexto
Criterios de T189. **Excepción del usuario (2026-11-30, chat):** se avanza sin terminar pm-169; el modelo se sustituye por uno falso en pruebas.

## 2. Diseño técnico
Puerto `IAssistantModel` en Application; `OpenAiCompatibleAssistantModel` (HttpClient) y `DisabledAssistantModel` en Infrastructure.

## 3. Persistencia, servicios y API
Variables `ASSISTANT_ENABLED`, `ASSISTANT_API_URL`, `ASSISTANT_API_KEY`, `ASSISTANT_MODEL`, `ASSISTANT_DAILY_BUDGET`. Sin persistencia.

## 4. Paquetes y costo
Sin paquetes ni recursos nuevos.

## 5. Archivos
`Application/Assistant/AssistantModel.cs`, `Infrastructure/Assistant/`, DI, middleware de errores, `.env.example`.

## 6. Riesgos y decisiones
- Formato «chat completions» compatible con OpenAI, autenticación Bearer y `max_completion_tokens`: confirmar con el proveedor de pm-169.
- Timeout de 30 s y salida de 1.000 tokens, provisionales.
- No se configuró el despliegue (Terraform): la función queda apagada.

## 7. Verificación
Build Release y suites Unit, Security y Contract; `scripts/check-sdd.ps1`.

## 8. Aprobación
- [x] Plan aprobado por el usuario en el chat el 2026-11-30.
