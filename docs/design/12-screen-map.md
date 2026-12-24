# 12 — Screen Map (Angular Routes)

Read directly from `frontend/src/app/app.routes.ts` (`Implemented`).

```mermaid
flowchart LR
  Home["/ (Landing)"]
  Listings["/listings (Search)"]
  Detail["/listings/:id (authGuard)"]
  About["/about"]
  Contact["/contact"]
  Check["/check (Public Checker)"]
  Login["/login"]
  Register["/register"]

  subgraph Seeker ["Seeker (seekerGuard)"]
    SN["/seeker/needs"]
    SM["/seeker/matches"]
    SI["/seeker/inquiries"]
    SF["/seeker/favorites"]
  end

  subgraph Owner ["Owner (ownerGuard)"]
    OL["/owner/listings (Active & History)"]
    ON["/owner/listings/new"]
    OE["/owner/listings/:id/edit"]
    OI["/owner/listings/:id/inquiries"]
    PF["/payments/fake"]
    PV["/payments/verify"]
  end

  subgraph Checker ["Checker (checkerGuard)"]
    CD["/checker"]
  end

  subgraph Admin ["Admin (adminGuard)"]
    AD["/admin (Sidebar Control Center)"]
  end

  Home --> Listings --> Detail
  Home --> About & Contact & Check & Login & Register
  Login --> Seeker & Owner & Checker & Admin
  OE --> PF --> PV
```
