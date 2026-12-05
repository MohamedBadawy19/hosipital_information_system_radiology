# Radiology Information System — Phase 1 ERD

Phase 1 stores users and patient records. `role_id` is an integer enum (1 Staff, 2 Patient), with no separate roles table. A user can create many patient records; every patient record has exactly one creator.

```mermaid
erDiagram
    USERS ||--o{ PATIENTS : creates

    USERS {
        int user_id PK
        int role_id "1 Staff, 2 Patient"
        string full_name
        string email UK
        string password_hash
        boolean is_active
        timestamp created_at
    }

    PATIENTS {
        int patient_id PK
        int created_by FK
        string full_name
        date date_of_birth
        string phone
        string email "optional"
        string photo_path "optional"
        timestamp created_at
        timestamp updated_at "optional"
    }
```

Phase 2 can extend this design with doctor, appointment, scan request, study, report, and file tables. Those tables are intentionally not part of the Phase 1 schema.
