# 09 — Matching Sequence Diagram

Housing Need matching and deduplicated `MatchAlert` generation (`Implemented`).

```mermaid
sequenceDiagram
  actor Admin
  actor Seeker
  participant API as API / MatchingService
  participant DB as SQL Server

  Admin->>API: Approve Listing
  API->>DB: Save Listing (Status = Approved)
  API->>DB: Load active complete HousingNeeds
  loop For each matching HousingNeed
    API->>DB: Check required criteria (Purpose, Type, Neighborhood, Beds, Budget, Facilities)
    alt No existing MatchAlert for pair
      API->>DB: Insert MatchAlert (unique pair)
      API->>DB: Insert Notification for Seeker
    end
  end
  Seeker->>API: GET /api/match-alerts
  API-->>Seeker: MatchAlerts with bilingual params
```
