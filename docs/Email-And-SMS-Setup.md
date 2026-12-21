# Email (Gmail SMTP) and SMS Setup Guide

## 1. Email Delivery with Gmail SMTP (Local Development)

`MailKitEmailService` reads SMTP settings from .NET configuration (`IConfiguration`). For local development, store credentials in **.NET User Secrets** so no passwords are ever committed to Git.

### Prerequisites
1. Enable **2-Step Verification** on your Google Account (`myaccount.google.com` → Security → 2-Step Verification).
2. Generate a **16-character Gmail App Password** (`myaccount.google.com` → Security → App passwords). Do **not** use your normal Gmail password.

### Configure .NET User Secrets
Run these commands in PowerShell from the repository root (`c:\Dev\AddisBet`):

```powershell
dotnet user-secrets set "Email:SmtpHost" "smtp.gmail.com" --project backend/AddisHousing.Api
dotnet user-secrets set "Email:SmtpPort" "587" --project backend/AddisHousing.Api
dotnet user-secrets set "Email:SenderEmail" "<your-gmail-address>" --project backend/AddisHousing.Api
dotnet user-secrets set "Email:SenderPassword" "<your-16-char-app-password>" --project backend/AddisHousing.Api
dotnet user-secrets set "Email:EnableSsl" "true" --project backend/AddisHousing.Api
```

### Restart & Test
1. Restart the backend API:
   ```powershell
   dotnet run --project backend/AddisHousing.Api --urls http://localhost:5050
   ```
2. Register a new account with an email address at `http://localhost:4200/register`.
3. Check your inbox (and Spam folder) for the 6-digit OTP email.
4. Enter the OTP on `/verify-email` to verify your account and receive the welcome email.
5. Test `/forgot-password` → `/reset-password` to verify password-reset OTP and confirmation email delivery.

### Supported Email Workflows
- Registration email verification OTP (`en` / `am`)
- Resend verification OTP (`en` / `am`)
- Welcome / congratulation email sent once after successful verification (`en` / `am`)
- Forgot-password OTP (`en` / `am`)
- Password-change confirmation email (`en` / `am`)

### Troubleshooting Common SMTP Failures
- **`535 5.7.8 Username and Password not accepted`:** Use a 16-character App Password (with 2-Step Verification enabled), not your regular Gmail password.
- **No email received and no error:** Check that `Email:SmtpHost` is set in User Secrets (if empty, `MailKitEmailService` intentionally skips sending in dev mode and logs only the email subject—never the email address or OTP).
- **Connection timeout / refused on port 587:** Check firewall/network restrictions blocking outbound port 587.

---

## 2. SMS OTP Status (Phase 1)

- Real SMS OTP delivery requires an external SMS provider (such as **Twilio** or **AfroMessage**) with an active account and API key.
- SMS provider credentials and integration are **not configured in Phase 1**.
- Phone-only registration currently works without SMS OTP verification (`IsEmailVerified` defaults to `true` when no email address is provided).
