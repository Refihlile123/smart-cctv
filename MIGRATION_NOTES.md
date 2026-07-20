# Migrating your CctvSimulator Repository to the Phase 1.5 Architecture

This migration introduces the Phase 1.5 architecture while preserving the existing PostgreSQL schema. Existing tables remain compatible, and the simulator continues writing raw data exactly as before. The new Rules Engine is responsible for interpreting detections and camera health events into Events and Alerts.

---

# Overview

The solution has been split into separate responsibilities:

| Project             | Responsibility                                                     |
| ------------------- | ------------------------------------------------------------------ |
| CctvSimulator       | Generates detections and camera health logs                        |
| CctvPhase1.Data     | Shared EF Core entities, DbContext and repositories                |
| RulesEngine         | Reads simulator output, evaluates rules, creates events and alerts |
| RulesEngine.Tests   | Unit tests for the Rules Engine                                    |
| CctvSimulator.Tests | Simulator tests                                                    |

---

# What Changed

## Shared Data Layer

The Entity Framework entities and DbContext were moved out of **CctvSimulator** into a dedicated shared project:

```
CctvPhase1.Data
```

The DbContext is now:

```
CctvPhase1DbContext
```

All table mappings, column names, foreign keys, indexes and default values remain identical to the original scaffolded database model.

No database schema changes were introduced.

---

## New RulesEngine Project

A completely separate Rules Engine was added.

Responsibilities include:

- Processing new detections
- Processing camera health logs
- Evaluating rules
- Creating Events
- Creating Alerts
- Logging audit records

The processing pipeline is:

```
Detection / CameraHealthLog
            │
            ▼
DetectionProcessor / HealthLogProcessor
            │
            ▼
      RuleEvaluator
            │
            ▼
 EventService / AlertService
            │
            ▼
     AuditLogService
```

---

## Repository Pattern

Database access is now encapsulated behind repositories instead of querying DbContext directly throughout the application.

Examples include:

- CameraRepository
- DetectionRepository
- RuleRepository
- EventRepository
- AlertRepository
- AuditLogRepository
- CameraHealthLogRepository

---

## Rule Strategy

Rule evaluation is now abstracted behind:

```
IRule
```

Current implementation:

```
TimeWindowRule
```

Additional rule types can be added later without modifying the processing pipeline.

---

## Detection → Event Relationship

The original assumption was that one Detection created exactly one Event.

The actual database schema supports:

```
Detection
      │
      ├── Event
      ├── Event
      └── Event
```

One detection may generate multiple events because a camera can belong to multiple zones.

The EF relationship was corrected to:

```csharp
entity.HasMany(d => d.Events)
      .WithOne(e => e.Detection)
      .HasForeignKey(e => e.DetectionId);
```

The repository now considers a Detection "processed" once any Event references it.

Pending detections are retrieved using:

```csharp
.Where(d => !d.Events.Any())
```

instead of loading every detection repeatedly.

---

## CameraHealthLog → Alert Relationship

The original implementation repeatedly processed every offline health log.

The actual database schema supports:

```
CameraHealthLog
        │
        └── Alert(s)
```

Pending health logs are now retrieved by excluding any log that already has an Alert.

Example:

```csharp
.Where(h =>
    h.Status == "offline" &&
    !h.Alerts.Any())
```

This prevents duplicate alerts from being generated on subsequent RulesEngine executions.

---

## Duplicate Processing Fix

A major improvement added after the initial migration was preventing duplicate processing.

Previously, every RulesEngine execution processed **all**:

- detections
- camera health logs

This caused duplicate:

- Events
- Alerts

Now:

- Detection processing only loads detections that have never produced an Event.
- Health log processing only loads offline logs that have never produced an Alert.

This makes the Rules Engine **idempotent**.

Running it repeatedly against unchanged data produces:

```
No pending detections to process

No pending health events to process
```

instead of creating duplicate records.

This behaviour is important not only for the simulator, but also for future video uploads, live camera streams, scheduled background processing and service restarts.

---

## Audit Log

A new table:

```
audit_log
```

records system actions such as:

- AlertCreated

This is additive only.

No existing tables were modified.

Run:

```bash
psql -h localhost -U postgres -d "smart cctv" -f smart_cctv_phase1_5_audit_log.sql
```

before running the Rules Engine.

---

## Configure the Development Environment

Before running either application, switch to the **Development** environment so `appsettings.Development.json` is loaded.

PowerShell:

```powershell
$env:DOTNET_ENVIRONMENT="Development"
```

You only need to do this once per PowerShell session.

---

## Seeder

A data seeder has been added.

```
CctvSimulator/
    Seeding/
        Seeder.cs
        SeedData.cs
        seed_data.json
```

The seeder:

- creates Zones
- creates Cameras
- creates Camera-Zone mappings
- creates Rules

Existing records are matched before inserting, making the process safe to run multiple times.

To seed the database:

```powershell
cd CctvSimulator
dotnet run -- seed
```

The seeder reads:

```
Seeding/seed_data.json
```

and inserts the configured seed data.

---

# Applying the Migration

1. Back up or commit your existing repository.

2. Copy the following projects into the solution:

```
CctvPhase1.Data
RulesEngine
RulesEngine.Tests
```

3. Replace:

```
CctvSimulator
CctvSimulator.Tests
```

with the migrated versions.

4. Replace:

```
CctvSimulator.sln
```

with the updated solution.

5. Execute:

```bash
psql -h localhost -U postgres -d "smart cctv" -f smart_cctv_phase1_5_audit_log.sql
```

6. Restore packages:

```bash
dotnet restore
```

7. Build:

```bash
dotnet build
```

8. Run tests:

```bash
dotnet test
```

Expected result:

```
Build succeeded

29 tests passed
```

9. Ensure the Development environment is active:

```powershell
$env:DOTNET_ENVIRONMENT="Development"
```

Configure the RulesEngine connection string using one of:

- `appsettings.Development.json`
- User Secrets
- Environment variable

```
CCTV_RULESENGINE__CONNECTIONSTRING
```

10. Navigate to the RulesEngine project:

```powershell
cd RulesEngine
```

Run the Rules Engine:

```powershell
dotnet run
```

Expected output after all existing data has been processed:

```text
Processing pending camera health events...
No pending health events to process

Processing pending detections...
No pending detections to process

Done.
```

If new detections or offline camera health logs are added later, only those new records will be processed.

---

# Configuration

The RulesEngine maintains its own configuration.

Example:

```json
{
  "RulesEngine": {
    "ConnectionString": "...",
    "MaxDbRetryAttempts": 3
  }
}
```

This is intentionally separate from the simulator configuration so each application can be configured independently while connecting to the same database.

---

# What Was NOT Changed

The migration intentionally leaves the following untouched:

- PostgreSQL schema
- Table names
- Column names
- Constraint names
- Existing simulator behaviour
- Existing connection strings
- Existing scenario file format

The simulator continues to write raw detections and camera health logs exactly as before.

Only the processing architecture has changed.

---

# Verification

The migration is considered successful if:

- The solution builds successfully.
- All unit tests pass.
- Running the RulesEngine creates Events and Alerts only for previously unprocessed records.
- Running the RulesEngine again immediately produces zero new Events and zero new Alerts.
- Newly inserted detections generate exactly one set of Events.
- Newly inserted offline camera health logs generate exactly one Alert.

This confirms that duplicate processing has been eliminated while preserving support for legitimate one-to-many relationships:

- Detection → Events
- CameraHealthLog → Alerts

The Rules Engine is therefore safe to run repeatedly and is ready for future extensions such as uploaded videos, live camera streams and scheduled background execution.
