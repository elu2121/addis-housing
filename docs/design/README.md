# Addis Housing — System Design Package

All diagrams are written in **Mermaid** with light, print-friendly styling and English labels. Each element is grounded in the actual repository code (`feat/inspection-payment`) and `docs/AddisHousing_SRS_V2_0.md`.

| # | File | Diagram Type | Shows | SRS Coverage |
|---|---|---|---|---|
| 01 | [01-use-case-diagram.md](01-use-case-diagram.md) | Use Case (Flowchart) | Actors (`Guest`, `Seeker`, `Owner/Agent`, `Checker`, `Admin`, `Trusted Organization`) & main use cases (`UC-01`–`UC-24`) | `FR-ACC-*` to `FR-SUB-*` |
| 02 | [02-system-architecture.md](02-system-architecture.md) | Architecture | Angular 22, ASP.NET Core .NET 11 4-layer API, SQL Server, external services | `NFR-*`, `FR-PAY-*`, `FR-MAP-*` |
| 03 | [03-erd.md](03-erd.md) | Entity-Relationship | All EF Core entities, keys, cardinalities, and main fields | `AppDbContext` (all modules) |
| 04 | [04-class-diagram.md](04-class-diagram.md) | Class Diagram | Core domain classes and application/infrastructure services | `Domain`, `Application`, `Infrastructure` |
| 05 | [05-listing-lifecycle.md](05-listing-lifecycle.md) | State Diagram | Listing statuses and transition events | `FR-LST-06`, `FR-INS-*`, `FR-AVL-*` |
| 06 | [06-posting-activity-diagram.md](06-posting-activity-diagram.md) | Activity (Swimlanes) | `Owner`, `System`, `Chapa`, `Admin`, `Checker` from form to publish | `FR-LST-*`, `FR-PAY-*`, `FR-INS-*` |
| 07 | [07-payment-sequence.md](07-payment-sequence.md) | Sequence | Fee quote, Chapa initialize, server-side verify, idempotency | `FR-PAY-01..07`, `FR-SCK-01` |
| 08 | [08-inspection-sequence.md](08-inspection-sequence.md) | Sequence | Assign checker, visit, area/availability correction, approve/reject, free resubmission | `FR-INS-01..07`, `FR-CHK-*` |
| 09 | [09-matching-sequence.md](09-matching-sequence.md) | Sequence | Publish listing / save Housing Need to deduplicated `MatchAlert` & `Notification` | `FR-NEED-01..06` |
| 10 | [10-login-sequence.md](10-login-sequence.md) | Sequence | Register, OTP verification (Email/SMS), login, 8h JWT, role redirect | `FR-ACC-01..09` |
| 11 | [11-deployment-diagram.md](11-deployment-diagram.md) | Deployment | Local development and proposed production topology | `Program.cs`, `appsettings.json` |
| 12 | [12-screen-map.md](12-screen-map.md) | Navigation Map | Angular routes by role (`Guest`, `Seeker`, `Owner`, `Checker`, `Admin`) | `app.routes.ts` |

## Image Export Note
Mermaid CLI (`mmdc`) is not installed locally in this environment, so PNG/SVG exports under `docs/design/images/` were **not** generated; all diagrams are preserved as valid Mermaid Markdown source ready to render in GitHub, VS Code, or `mmdc`.
