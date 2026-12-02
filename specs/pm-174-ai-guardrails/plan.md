# Plan — pm-174-ai-guardrails

> Derivado de [spec.md](spec.md). Fecha: 2026-11-30.

## 1. Contexto
Criterios de T192. **Excepción del usuario (2026-11-30, chat):** se avanza sin terminar pm-169; el modelo se sustituye por uno falso en pruebas.

## 2. Diseño técnico
Instrucciones fijas en mensaje de sistema; datos, historial y pregunta como mensajes de usuario o asistente; saneado y aviso en el servidor.

## 3. Persistencia, servicios y API
Sin cambios de persistencia.

## 4. Paquetes y costo
Sin paquetes ni recursos nuevos.

## 5. Archivos
`Application/Assistant/AssistantPrompt.cs` y pruebas.

## 6. Riesgos y decisiones
- CA-01 a CA-04 dependen del modelo: no se dan por cumplidos hasta ejecutar pm-177.
- Texto del aviso provisional.
- El historial del cliente puede falsificar turnos del asistente; solo afecta a su propia sesión.

## 7. Verificación
Build Release y suites Unit, Security y Contract; `scripts/check-sdd.ps1`.

## 8. Aprobación
- [x] Plan aprobado por el usuario en el chat el 2026-11-30.
