# 06 — Posting Activity Diagram (Swimlanes)

End-to-end flow from listing creation to publication.

```mermaid
flowchart TB
  subgraph Owner ["Owner"]
    O1["Fill listing form + photos (1-10)"]
    O2["Choose Free/Featured/Premium + Express"]
    O3["Pay posting fee"]
  end

  subgraph System ["System (API)"]
    S1["Validate fields & min price / AreaSqm > 0"]
    S2["Compute quote from FeeSettings + discount"]
    S3["Verify tx_ref, amount, ETB (idempotent)"]
  end

  subgraph Chapa ["Chapa (or Dev Fake)"]
    C1["Checkout & payment result"]
  end

  subgraph Admin ["Admin"]
    A1["Assign Checker"]
    A2["Approve & Publish (or Reject)"]
  end

  subgraph Checker ["Checker"]
    K1["Visit site & inspect"]
    K2["Optional area/availability edit + reason"]
    K3["Approve or Reject inspection"]
  end

  O1 --> S1 --> O2 --> S2 --> O3 --> C1 --> S3 --> A1 --> K1 --> K2 --> K3 --> A2
```
