# 11 — Deployment Diagram

Development setup (`Implemented`) and proposed production deployment (`Planned`).

```mermaid
flowchart LR
  subgraph Dev ["Local Development (Implemented)"]
    B1["Browser (localhost:4200)"]
    FE1["Angular Dev Server (ng serve)"]
    API1["ASP.NET Core API (localhost:5050)<br/>Chapa:UseFake = true"]
    DB1[("SQL Server Express<br/>AddisHousingDev")]
    B1 --> FE1
    B1 --> API1
    API1 --> DB1
  end

  subgraph Prod ["Proposed Production (Planned)"]
    B2["User Browser (HTTPS)"]
    FE2["Static Web Host / CDN"]
    API2["ASP.NET Core Host (HTTPS)<br/>Real Chapa / SMTP / AfroMessage"]
    DB2[("Managed SQL Server")]
    B2 --> FE2
    B2 --> API2
    API2 --> DB2
  end
```
