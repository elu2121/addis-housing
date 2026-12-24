# 02 — System Architecture

Actual layered architecture from `frontend/` and `backend/AddisHousing.slnx`.

```mermaid
flowchart TB
  subgraph Client ["Frontend — Angular 22.3.1 (Implemented)"]
    SPA["Standalone Components + ngx-translate (en/am)<br/>Plain CSS Design Tokens + Leaflet"]
  end

  subgraph Backend ["Backend — ASP.NET Core .NET 11 (Implemented)"]
    API["AddisHousing.Api<br/>15 Controllers, JWT Bearer (8h),<br/>AuthRateLimit, CORS"]
    APP["AddisHousing.Application<br/>DTOs, Interfaces, ServiceResult<T>"]
    DOM["AddisHousing.Domain<br/>Entities & Enums"]
    INF["AddisHousing.Infrastructure<br/>EF Core, Services, LocalPhotoStorage"]
  end

  subgraph Data ["Data Layer (Implemented)"]
    SQL[("SQL Server Express<br/>AddisHousingDev (EF Core 11.0.1)")]
    FS[("Local File Storage<br/>AppData (outside wwwroot)")]
  end

  subgraph External ["External Services"]
    CHAPA["Chapa API<br/>(Real + Dev Fake Mode — Implemented)"]
    SMTP["SMTP / MailKit<br/>(Email OTP & Alerts — Implemented)"]
    SMS["AfroMessage API<br/>(SMS OTP — Implemented)"]
    OSM["OpenStreetMap Tiles<br/>(Neighborhood Map — Implemented)"]
  end

  SPA -- "HTTP/JSON + Bearer JWT" --> API
  SPA -- "Tile Requests" --> OSM
  API --> APP
  API --> INF
  INF --> APP
  APP --> DOM
  INF --> DOM
  INF --> SQL
  INF --> FS
  INF --> CHAPA
  INF --> SMTP
  INF --> SMS
```
