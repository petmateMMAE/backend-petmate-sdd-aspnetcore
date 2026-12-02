# Plan — pm-172 ai-pet-context

> Derivado de [spec.md](spec.md). Fecha: 2026-11-29.

## 1. Contexto
Criterios pm-172#CA-01 a CA-04 (T190).
**Excepción del usuario (2026-11-29, chat):** se inicia sin proveedor aunque dependencias implementadas siguen sin cierre formal.

## 2. Diseño técnico
`GetPetAssistantContextQuery(ownerId, petId)` devuelve `null` si la mascota no es propia; si lo es, un JSON con ficha y carnet. Lo consumirá pm-173. Incluye solo campos elegidos explícitamente.

## 3. Persistencia y servicios
Solo lectura con los repositorios existentes, siempre filtrando por `petId` y `ownerId`. Sin caché.

## 4. API y contratos
Sin rutas.

## 5. Paquetes y costo
Sin paquetes ni servicios nuevos.

## 6. Archivos
`Application/Assistant/PetAssistantContext.cs`, registro DI y pruebas unitarias.

## 7. Riesgos y decisiones
- Tamaño provisional: 12.000 caracteres (ajustar con pm-169).
- Orden de recorte: alergias y condiciones activas primero; después lo más reciente.
- No se envían el nombre del negocio ni «aplicada por» (pueden identificar personas); solo si el registro es del dueño o de un negocio.
- Los textos libres pueden contener datos personales escritos por su autor; no se filtran. El tratamiento contra inyección es de pm-174.

## 8. Verificación
`dotnet build PetMate.sln -c Release` y `dotnet test` de las suites Unit, Security y Contract; `scripts/check-sdd.ps1`.

## 9. Aprobación
- [x] Plan aprobado por el usuario en el chat el 2026-11-30.
