# Design

## Screens and navigation

```mermaid
flowchart LR
    Login["Login"] -->|Admin| History["Run history"]
    Login -->|Viewer| NoAccess["No access"]
    History -->|select a run| Review["Run review"]
    Review -->|back| History
    History <-->|nav bar| Preview["Replenishment preview"]
    Any["Any page"] -.->|401: session expired| Login
```

- Every page except Login needs a signed-in user; History, Review and Preview need the **Admin** role
  (the API enforces the same rules: 401 signed out, 403 Viewer).
- After a session expires the user signs in again and returns to the page they were on.

## Wireframes

### Login

```
+--------------------------------------------------+
| Replenishment Review                             |
+--------------------------------------------------+
|                                                  |
|         +------------------------------+         |
|         | Sign in                      |         |
|         | [ Your session has expired ] |  <- only after a 401
|         | Email     [________________] |         |
|         | Password  [________________] |         |
|         | [ Invalid email or password ]|  <- on failure
|         | (Sign in)                    |         |
|         +------------------------------+         |
+--------------------------------------------------+
```

### Run history (Admin)

```
+-----------------------------------------------------------------+
| Replenishment Review  Run history  Preview   admin@.. Sign out  |
+-----------------------------------------------------------------+
| Run history                                                     |
| +-----------+------------+-------------------------+           |
| | Run       | Date       | Total allocated units   |           |
| +-----------+------------+-------------------------+           |
| | R-102  >  | 14 Sep 2026|                       5 |           |
| | R-101  >  | 13 Sep 2026|                       1 |           |
| +-----------+------------+-------------------------+           |
| (Previous)  Page 1 of 1 · 2 runs  (Next)                        |
+-----------------------------------------------------------------+
  Loading: "Loading runs…"   Empty: "No allocation runs yet."
  Error: message + correlation id + (Try again)
```

### Run review (Admin)

```
+-----------------------------------------------------------------+
| < Run history                                                   |
| Run R-102 · 14 Sep 2026                                         |
| +---------+---------+-----------+----------+----------+         |
| | Gaps 3  | Short 11| Alloc 5   | Remain 6 | Except 2 |  <- whole-run totals
| +---------+---------+-----------+----------+----------+         |
| [x] Show exceptions only                                        |
| +-----+-------+-------+------------+-----+-----+-----+--------+ |
| | Gap | Store | Brand | Product    |Short|Alloc|Remain| Status| |
| +-----+-------+-------+------------+-----+-----+-----+--------+ |
| | G-01| A     | X     | Frames     |  5  |  3  |  2  | Partial| |
| | G-03| C     | Y     | Sunglasses |  4  |  0  |  4  | Unfill | |
| +-----+-------+-------+------------+-----+-----+-----+--------+ |
+-----------------------------------------------------------------+
  Not found: "Run R-999 was not found."   Empty filter: "No exceptions in this run."
```

### Replenishment preview (Admin)

```
+-----------------------------------------------------------------+
| Replenishment preview  (calculation only, nothing is saved)     |
| Remaining shortfall [ 5 ]                                       |
|                                                                 |
| Earlier allocations to the store     Warehouse stock (ranked)   |
| SKU [ A ] Units [ 1 ] (x)            SKU [ A ] Units [ 3 ] (x)  |
| (+ Add SKU)                          SKU [ B ] Units [ 3 ] (x)  |
|                                      (+ Add SKU)                |
| (Preview)                                                       |
|-----------------------------------------------------------------|
| Result                                                          |
| +------+-----------+                                            |
| | SKU  | New units |   Total new units: 3                       |
| | A    | 1         |   Units still needed: 2                    |
| | B    | 1         |   Stopped because: breadth limit (85%)     |
| | C    | 1         |                                            |
| +------+-----------+                                            |
+-----------------------------------------------------------------+
  Validation: each field error shown next to its field (from the API's 400 response).
```

## Data model (ER diagram)

```mermaid
erDiagram
    allocation_runs ||--o{ gaps : "has"
    gaps ||--o{ allocation_batches : "filled by"
    users ||--o{ user_roles : ""
    roles ||--o{ user_roles : ""

    allocation_runs {
        int id PK
        varchar(20) run_code UK "e.g. R-102"
        date run_date
    }

    gaps {
        int id PK
        int allocation_run_id FK
        varchar(20) gap_code "unique per run, e.g. G-01"
        varchar(50) store_code
        varchar(100) brand
        varchar(100) product_type
        numeric shortfall "precision 10,2; may be fractional; >= 0"
    }

    allocation_batches {
        int id PK
        int gap_id FK
        varchar(20) batch_code "unique per gap"
        int units ">= 0"
    }

    users {
        text id PK
        varchar email UK
        text password_hash
        int access_failed_count
        timestamptz lockout_end
    }

    roles {
        text id PK
        varchar name UK "Admin, Viewer"
    }

    user_roles {
        text user_id PK, FK
        text role_id PK, FK
    }
```
