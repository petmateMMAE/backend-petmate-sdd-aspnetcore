# Plan — pm-175-ai-usage-limits

> Derivado de [spec.md](spec.md). Fecha: 2026-11-30.

## 1. Contexto
Criterios de T193. **Excepción del usuario (2026-11-30, chat):** se avanza sin terminar pm-169; el modelo se sustituye por uno falso en pruebas.

## 2. Diseño técnico
Reutiliza `IAuthAttemptThrottle` (Redis Auth, atómico y fail closed) con sujeto por día de America/Mexico_City; primero cupo de usuario y después global.

## 3. Persistencia, servicios y API
Claves en Redis Auth con TTL hasta medianoche.

## 4. Paquetes y costo
Sin paquetes ni recursos nuevos.

## 5. Archivos
`Application/Assistant/AskAssistant.cs` y pruebas.

## 6. Riesgos y decisiones
- Un rechazo del presupuesto global también consume cupo del usuario.
- Las claves del cupo usan Redis Auth (`noeviction`).
- Presupuesto global sin valor definido: sin él la función está apagada.

## 7. Verificación
Build Release y suites Unit, Security y Contract; `scripts/check-sdd.ps1`.

## 8. Aprobación
- [x] Plan aprobado por el usuario en el chat el 2026-11-30.
