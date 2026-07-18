# CCTV Simulator — Phase 1

## What this is

A data-level simulator. It does not generate video, RTSP streams, or
run any computer vision. It exists to produce the raw input for Phase 1's
"See" step (Section 5 of the Smart CCTV vision document), producing
person/motion detections and camera health state changes.

It writes directly into two tables from the Phase 1 database design:

- `detections` — one row per simulated person/motion event
- `camera_health_logs` — one row per simulated online/offline/tamper state change

It never writes to `events`, `rules`, or `alerts`. Turning a detection
into an event or alert is the responsibility of the Rules Engine,
which consumes `detections` and `camera_health_logs` exactly as a future
real video-processing pipeline will.

---

## Project structure

```text
CctvSimulator.sln
CctvSimulator/
  Configuration/
    SimulatorOptions.cs
  Data/
    CctvSimulatorDbContext.cs
  Entities/
    Camera.cs
    Zone.cs
    CameraZoneMapping.cs
    Rule.cs
    Detection.cs
    Event.cs
    Alert.cs
    CameraHealthLog.cs
    GuardShift.cs
  Models/
    ScenarioConfig.cs
  Services/
    IScenarioLoader.cs
    ScenarioLoader.cs
    ISimulationClock.cs
    SimulationClock.cs
    ISimulationClockFactory.cs
    ISimulatorDbWriter.cs
    SimulatorDbWriter.cs
    ScenarioRunner.cs
  scenarios/
  Program.cs
  appsettings.json

CctvSimulator.Tests/
  ScenarioLoaderTests.cs
  ScenarioRunnerTests.cs
  SimulatorDbWriterTests.cs
```

---

## Design choices

- EF Core, scoped only to the tables this simulator needs (`cameras`,
  `detections`, and `camera_health_logs`).
- No database migrations. The simulator is a client of the Phase 1
  schema, not its owner.
- IDbContextFactory is used instead of injecting a long-lived
  `DbContext`, making the simulator safe for console execution.
- Npgsql retry policy (`EnableRetryOnFailure`) handles transient
  database failures.
- Database-first approach — The EF Core entities were generated from the existing PostgreSQL database, so the project uses the database structure that already exists.
- Dependency Injection + Generic Host keeps `Program.cs` lightweight
  while making services unit-testable.
- Structured logging through `ILogger`.
- Connection strings are never committed to source control.
- Unit tests use the EF Core InMemory provider.

---

# Setup

```bash
dotnet restore
dotnet build
```

The Phase 1 database schema must already exist, and the cameras referenced
inside scenario files must exist in the `cameras` table.

---

# Configuring the connection string

Choose one of the following options.

## Option 1 — User Secrets (Recommended)

```bash
cd CctvSimulator
dotnet user-secrets set "Simulator:ConnectionString" "Host=localhost;Database=smart cctv;Username=postgres;Password=yourpassword"
```

Keeps credentials outside the repository.

---

## Option 2 — appsettings.Development.json (Recommended for local development)

Create an appsettings.Development.json file next to
appsettings.json.

```json
{
  "Simulator": {
    "ConnectionString": "Host=localhost;Port=5432;Database=smart_cctv;Username=postgres;Password=yourpassword"
  }
}
```

Important

- `appsettings.Development.json` should be listed in `.gitignore`.
- Do not commit this file.
- `appsettings.json` should contain an empty connection string (or placeholder) so the repository never contains real credentials.

Example:

```json
{
  "Simulator": {
    "ConnectionString": ""
  }
}
```

---

## Option 3 — Environment Variable

### Windows PowerShell

```powershell
$env:CCTV_SIMULATOR__CONNECTIONSTRING="Host=localhost;Database=smar cctv;Username=postgres;Password=yourpassword"
```

### Linux/macOS

```bash
export CCTV_SIMULATOR__CONNECTIONSTRING="Host=localhost;Database=smart_cctv;Username=postgres;Password=yourpassword"
```

---

# Selecting the environment

During local development, run the simulator in the Development
environment.

### Windows PowerShell

```powershell
$env:DOTNET_ENVIRONMENT="Development"
```

### Linux/macOS

```bash
export DOTNET_ENVIRONMENT=Development
```

If this variable is not set, ASP.NET/.NET defaults to Production.

---

# Running a scenario

```bash
cd CctvSimulator

dotnet run -- scenarios/anomaly_server_room.json
```

Example:

```bash
dotnet run -- scenarios/normal_day.json
```

---

# Running the tests

```bash
cd CctvSimulator.Tests

dotnet test
```

---

# Included scenarios

| File | Purpose |
|------|---------|
| `normal_day.json` | Normal expected activity during business hours. |
| `anomaly_server_room.json` | Demonstrates the document's worked example (Entrance = expected, Server Room at 02:00 = anomaly after the Rules Engine evaluates it). |
| `camera_offline.json` | Simulates a camera going offline and recovering. |

---

# Scenario file format

```json
{
  "name": "string",
  "description": "string",
  "speedMultiplier": 600,
  "startTime": "2026-07-19T00:00:00",
  "events": [
    {
      "cameraId": 1,
      "detectionType": "person",
      "offsetSeconds": 32400,
      "confidenceScore": 0.91
    }
  ],
  "healthEvents": [
    {
      "cameraId": 1,
      "status": "online",
      "offsetSeconds": 0
    }
  ]
}
```

`offsetSeconds` is relative to `startTime`.

`speedMultiplier` controls playback speed.

Scenario validation rejects unsupported detection types and health states
before anything is written to the database.

---

# What's deliberately not here

- No RTSP or video streaming.
- No computer vision.
- No AI inference.
- No rule evaluation.
- No event generation.
- No alert generation.
- No network simulation.
- No severity or escalation logic.
- No analytics.
- No database-backed scenario library.

Those capabilities belong to later components of the Smart CCTV platform,
beginning with the Rules Engine and eventually the Video Processing
pipeline.