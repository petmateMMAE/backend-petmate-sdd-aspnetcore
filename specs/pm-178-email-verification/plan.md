# Plan — pm-178-email-verification

## Enfoque
- `UsersController`: `POST users/me/resend-verification` y `POST users/me/verify-email` (política `users`, claim `sub`).
- Casos de uso `ResendVerificationHandler` y `VerifyEmailHandler` en `Application/Authentication/EmailVerification.cs`; código de 6 dígitos con `RandomNumberGenerator`, hash SHA-256 de `userId:código` guardado con la misma forma que los tokens de restablecimiento (`PasswordResetToken`) en la colección `email_verifications` (TTL 1 día), un solo uso atómico.
- `IEmailSender.SendVerification` (ACS, Resend y deshabilitado). Límites con `IAuthAttemptThrottle` (`verify-email` 5/15 min, `resend-verification` 3/15 min).
- Pruebas: unitarias (`EmailVerificationTests`) y de contrato (`users-me-resend-verification`, `users-me-verify-email`). Contratos: `docs/api/endpoints.md`, `docs/testing/endpoints.md`.

## Costos y dependencias
Sin paquetes ni servicios nuevos (costo $0); usa el ACS Email ya aprobado y MongoDB Atlas.
