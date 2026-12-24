# 10 — Login & Verification Sequence Diagram

Registration, OTP verification (Email / SMS), 8h JWT login, and role redirect (`Implemented`).

```mermaid
sequenceDiagram
  actor User
  participant UI as Angular UI
  participant API as AuthController
  participant OTP as Email / AfroMessage SMS
  participant DB as SQL Server

  User->>UI: Register (Email and/or Phone + Password)
  UI->>API: POST /api/auth/register
  API->>DB: Create User (unverified) + hashed OTP (10m, max 5 tries)
  API->>OTP: Send 6-digit code
  UI->>API: POST /api/auth/verify-email or /verify-phone
  API->>DB: Mark verified
  User->>UI: Login
  UI->>API: POST /api/auth/login
  API-->>UI: 8h JWT (sub, is_seeker, is_owner, is_admin, is_checker)
  UI->>UI: Store token & redirect based on role claims
```
