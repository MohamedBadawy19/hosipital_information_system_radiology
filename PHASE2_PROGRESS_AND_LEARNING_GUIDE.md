# Phase 2 progress and learning guide

This is a local learning document for this project. It has not been committed or pushed.

## What the project is

The application is one ASP.NET Core MVC project. A browser sends a request to a controller. The controller checks the request and caller, then calls a service. The service contains the feature rules and uses `AppDbContext` to read or write PostgreSQL through EF Core. Razor views render the response.

```text
Browser → Controller → Feature service → AppDbContext → PostgreSQL
                         ├── Calendar service → Google Calendar or fake provider
                         ├── File storage service → private App_Data folder
                         └── Audit service → audit_logs table
```

`Program.cs` is the composition root: it registers each interface and implementation, then installs authentication, authorization, error handling, static files, routing, and health checks. The application uses cookie authentication. A role claim carries `Staff`, `Patient`, `Doctor`, or `Admin`; service methods still check record ownership for patient and doctor data.

## Member 1 check

I pulled the seven newer commits before continuing. They contained account/security work, the initial Doctor/Admin role migration, the account and user administration services, and the start of doctor and visit work. That confirms Member 1’s foundation work was present on the remote branch.

The foundation was not complete there: the remote model snapshot did not contain the Phase 2 feature tables, the patient account was not linked to a patient record, and the audit, contact inbox, and dashboard implementations were absent. Those gaps have now been filled locally:

- Added the `AuditLog` model and `IAuditService`/`AuditService`.
- Added public contact submission, an admin inbox, and mark-as-read action.
- Added an admin dashboard for patient count, appointments by status, scan requests by status, visits by month, and unread messages.
- Added an error page with a request ID and `/health` database check.
- Expanded development seed data to create linked patient accounts, two doctor profiles, 25 patients, and sample appointment, visit, and scan states.
- Added a Phase 2 EF migration and regenerated `schema.sql`.

## Features now present

### Accounts and doctors

The existing AccountService handles login and patient registration. Registration now asks for name, email, date of birth, phone, and password, then creates the `users` and `patients` rows together so the patient can open their own profile. Admins can create internal accounts and activate or deactivate users. Creating a Doctor account also creates its Doctor profile.

`DoctorController` and `DoctorService` show doctor profiles and allow the doctor or an admin to edit them. A doctor’s `CalendarId` is integration data; it should not be displayed on public pages.

### Patients, visits, and profile

`PatientService` owns patient queries, paging, photo persistence, and profile retrieval. `PatientsController` receives form requests and returns views. Patient profile data includes visits, upcoming appointments, scan requests, reports, and files. Patient users are scoped to their linked record; doctors are scoped to patients they have treated or booked.

`VisitService` validates the selected patient, doctor, and appointment. A doctor can create a visit only for their own account. A linked visit must match the booked appointment’s patient and doctor. After saving the visit, the service marks that appointment completed through `IAppointmentService`. Visit editing and deletion are also limited to the owning doctor.

### Appointments and calendar

`AppointmentsController` handles HTTP form and redirect behavior. `AppointmentService` owns availability, role checks, overlap checks, state rules, database writes, and audit calls. Its interface is `IAppointmentService`.

Slot length and opening hours are in `appsettings.json`. The service offers weekday slots, rejects past or misaligned times, verifies active patients and doctors, and checks that patients and doctors do not overlap an existing booked appointment. PostgreSQL filtered unique indexes are the final race guard for equal patient/doctor start times; a PostgreSQL unique violation becomes a clear “slot was just taken” result.

Appointments use `Booked`, `Completed`, and `Cancelled`. Only a future Booked appointment can be rescheduled; only a Booked appointment can be cancelled. The same row is updated, so cancelled appointments remain in history and release their slot.

`ICalendarService` isolates calendar behavior. The default `FakeCalendarService` logs create/update/delete operations and works offline. Select `Calendar:Provider` as `Google` to use the REST adapter. The calendar title contains a patient number, not the patient’s name. Google calls happen after the database save, use a five-second timeout, and store `calendar_event_id` and `calendar_sync_status`. Staff/Admin can retry a failed sync from the list.

### Radiology requests and private files

`ScanRequestService` is the only place that advances request status:

```text
Requested → Scheduled → Performed → Reported
     └──────────────→ Cancelled
```

Doctors create requests and report performed scans. Staff/Admin schedule requests and mark them performed, which requires at least one attached file categorized as a scan. A doctor can amend their own report; the audit action distinguishes an amendment.

`FileStorageService` stores uploads outside `wwwroot` under `App_Data/uploads/files`. It uses a random stored name, checks extension and file signature, enforces the configured size limit, and chooses content type on the server. `PatientFilesController.Download` checks role/ownership and hides a patient’s unreleased scan files; it also sets `X-Content-Type-Options: nosniff`. File inputs are limited to JPG, PNG, PDF, and DICOM.

### Oversight and public contact

`ContactController` is anonymous and validates message fields before calling `ContactService`. A hidden honeypot catches simple automated submissions. The admin inbox shows messages and marks them read.

`DashboardService` aggregates database counts rather than calculating them in the controller. `AdminController` protects dashboard, message, and paginated audit pages with the Admin role. Important appointment, visit, scan, file, account, and contact actions write audit rows.

## How the database is put together

Each C# entity describes a table. `AppDbContext` exposes a `DbSet` and maps names, constraints, indexes, and relationships. The feature model is:

```text
User ──< Patient (optional user link)
User ──1 Doctor
Patient ──< Appointment >── Doctor
Patient ──< Visit >── Doctor
Appointment ──0..1 Visit
Patient ──< ScanRequest ──0..1 Visit
Patient ──< PatientFile ──0..1 ScanRequest
User ──< AuditLog
ContactMessage (independent inbox record)
```

`20261220182555_Phase2Core` adds the Phase 2 tables and patient account link after the earlier migrations. It includes the appointment time check, the two filtered booked-slot indexes, scan status check, unique optional patient account link, and restrictive foreign-key behavior. `schema.sql` is the idempotent SQL generated from the migrations.

To reproduce the schema on a machine with PostgreSQL available:

```powershell
dotnet ef database update
dotnet run
```

In Development, `DbSeeder` adds demo accounts and records. The seed passwords are visible in `Data/Seeding/UserSeeder.cs` and are for a disposable local database only. The project’s connection string in this checkout is blank, so set `ConnectionStrings:DefaultConnection` with .NET user secrets before connecting to a local database.

## How to follow one request

For a booking, start at `Views/Appointments/Form.cshtml`, follow the POST to `AppointmentsController.Create`, then follow the `IAppointmentService.BookAsync` call into `AppointmentService`. That method validates ownership and the slot, saves the row, calls the calendar abstraction, updates sync status, and writes an audit row. EF mapping for the row is in `Data/Configurations/AppointmentConfiguration.cs`. The result returns to the controller, which redirects to the appointments list.

For a scan report, start at `Views/ScanRequests/Index.cshtml`, follow the `Report` form to `ScanRequestsController.Report`, then to `ScanRequestService.ReportAsync`. That service checks the doctor/request relationship and allowed state, updates the report columns, and records an audit action.

For a private file, follow `PatientFilesController.Upload` to `FileStorageService.SaveAsync`. The file is stored first; the controller then saves its metadata row. If saving the row fails, it deletes the stored file. Downloads go through `PatientFilesController.Download`, which authorizes the record before returning bytes.

## Verification run here

- `dotnet build --no-restore` succeeds with 0 warnings and 0 errors.
- `dotnet ef migrations has-pending-model-changes --no-build` reports no model changes after `Phase2Core`.
- `dotnet ef migrations script --idempotent --no-build --output schema.sql` completed successfully.
- `git diff --check` reports no whitespace issues.

The PostgreSQL server is not running at the configured local endpoint in this environment. The migration list command could not connect to localhost:5432, so I did not apply the migration or claim end-to-end database, browser, or Google API tests. The build and EF model checks do not replace those integration checks.

## Remaining decisions and limits

- The application currently stores appointment/visit timestamps as PostgreSQL `timestamp without time zone` and uses the server’s local clock. The newer team guide asks for UTC storage and clinic-local display; that needs one agreed timezone conversion rule before real schedules are stored.
- The Google adapter expects a short-lived configured OAuth access token. It does not implement service-account JWT creation or token renewal. The fake provider is the safe offline default.
- The list pages and service rules are present, but a formal role-by-URL test matrix and automated test project have not been added. The local PostgreSQL and Google integration still need a configured test run.
- The appointment form’s patient/doctor selectors and scan forms are deliberately plain. The main booking rules are in services so they remain readable even if the UI is later improved.
- The contact honeypot is a simple spam filter, not a rate limiter. The admin messages list is not yet paginated.
- The project still needs team review of migration naming/ownership, the ERD/workflow diagrams, role-based browser testing, phone-width review, and real Google create/update/delete testing before a full demo.

## Rebuilding this structure from scratch

1. Agree on table fields, keys, relationships, status values, and role ownership.
2. Add entities and enums with no database or screen logic inside them.
3. Map database names and constraints centrally in EF configuration.
4. Generate and review one migration; regenerate SQL from that migration.
5. Define one service interface per feature and one shared caller identity/result contract.
6. Put each business decision in its feature service; let the database enforce the final uniqueness rules.
7. Keep controllers thin and use form-specific ViewModels rather than binding database entities.
8. Put external services such as calendar and private storage behind interfaces.
9. Add role checks in controllers and ownership checks in services.
10. Seed disposable development data, build, apply migrations locally, then test each journey and failure path.
