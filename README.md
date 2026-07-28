# Smart CCTV

## Overview

Smart CCTV is a modular video analytics platform centered around offline surveillance video processing. It processes recorded CCTV footage, detects objects and motion, tracks objects across frames, and writes clean, deduplicated detection records into PostgreSQL. Those detections are then evaluated by a separate Rules Engine to produce Events and Alerts.

The project currently supports **two detection sources**:

- **Offline video processing (primary)** using YOLOv8 object detection and OpenCV motion detection.
- **JSON scenario simulation (secondary)** for deterministic testing, demonstrations, database seeding, and Rules Engine validation.

Given a video file, the system answers three fundamental questions:

- **What objects are present?** (Person, Vehicle, Bicycle, Backpack, Cell Phone)
- **Was anything moving?** (Motion detection using OpenCV MOG2)
- **When, and for how long?** (Each detection is stored as a time segment with a start time and end time rather than one database row per frame.)

The repository has evolved considerably since it began as a JSON-driven simulator. Real video processing is now the primary workflow, while the original simulator remains part of the solution as a deterministic testing tool.

For the complete architectural evolution of the project, see **[`MIGRATION_NOTES.md`](./MIGRATION_NOTES.md)**.

---

# System Architecture

```text
                              Video File
                                   │
                    ┌──────────────┴──────────────┐
                    ▼                              ▼
          YOLO Object Detector           MOG2 Motion Detector
                    │                              │
                    ▼                              ▼
        Lightweight Object Tracker         Motion Segmentation
                    │                              │
                    └──────────────┬───────────────┘
                                   ▼
                       CctvPhase1.Ingestion
                        Detection Ingestion
                                   │
                                   ▼
                           PostgreSQL Database
                                   │
                                   ▼
                              Rules Engine
                                   │
                         ┌─────────┴─────────┐
                         ▼                   ▼
                       Events             Alerts
```

Both the video processor and the JSON simulator implement the same ingestion contracts (`IDetectionSource`) provided by **CctvPhase1.Ingestion**. This allows either detection source to feed the remainder of the processing pipeline without changing the Rules Engine or the shared database layer.

Object detection and motion detection are completely independent systems that execute on every frame.

- **YOLOv8** answers _"What objects are present?"_
- **OpenCV MOG2** answers _"Is anything moving?"_

These are intentionally separate signals. A person standing still is therefore a perfectly valid result:

```text
Persons: 1
Motion Detected: No
```

---

# Solution Structure

The repository retains the historical solution name `CctvSimulator.sln` because the project originally began as a JSON scenario simulator before evolving into a complete video analytics pipeline.

```text
CctvSimulator.sln

CctvVideoProcessor/
    Primary video processing pipeline
    YOLO object detection
    Lightweight object tracking
    Motion detection
    Motion segmentation
    Annotated video generation
    Detection writer

CctvPhase1.Ingestion/
    Shared ingestion contracts
    IDetectionSource
    IDetectionWriter
    DetectionIngestionRunner

CctvPhase1.Data/
    Shared Entity Framework Core models
    DbContext
    Repositories
    Database mappings

RulesEngine/
    Detection processing
    Camera health processing
    Rule evaluation
    Event generation
    Alert generation
    Audit logging

CctvSimulator/
    JSON scenario simulator
    Synthetic detection generator
    Database seeding
    Rules Engine testing

RulesEngine.Tests/
CctvSimulator.Tests/
```

> **Note**
>
> `CctvVideoProcessor` is currently the newest and most algorithmically complex project in the solution and does not yet have a dedicated unit test project. See **Known Limitations**.

---

# Components

## CctvVideoProcessor

The primary entry point of the system.

Responsibilities include:

- Reading offline video files
- Running YOLOv8 object detection
- Tracking detected objects across frames
- Detecting motion using OpenCV MOG2
- Grouping continuous motion into segments
- Producing annotated output videos
- Writing completed detections into PostgreSQL

> **Licensing note:** the bundled YOLOv8n model (`CctvVideoProcessor/Assets/yolov8n.onnx`) is exported from Ultralytics' YOLOv8, which is licensed **AGPL-3.0**. This is fine for personal, portfolio, and development use. Deploying this system as a network-accessible service would trigger AGPL's copyleft requirements — either making the connected source available, or obtaining an Ultralytics Enterprise License. See `CctvVideoProcessor/Assets/NOTICE_yolov8n.md`.

**Why object tracking exists:** YOLO detects independently on every frame, with nothing to stop the same person from being "detected" 400 times across 400 frames. A lightweight IoU-based tracker sits between detection and storage specifically to prevent that — it matches each frame's boxes against objects it's already following, and stores one record per distinct object rather than one per frame:

```text
Person detected in every one of 400 frames  →  stored as: 1 Person
```

---

## CctvPhase1.Ingestion

A shared library that defines the ingestion contracts used throughout the solution.

Core interfaces include:

- `IDetectionSource`
- `IDetectionWriter`
- `DetectionIngestionRunner`

Today, there are two implementations of `IDetectionSource`:

- `CctvVideoProcessor` (primary)
- `CctvSimulator` (testing and deterministic scenarios)

This shared abstraction allows new detection sources to be introduced without changing downstream processing.

---

## CctvPhase1.Data

Shared Entity Framework Core data layer used by every application in the solution.

Responsibilities include:

- EF Core entities
- `CctvPhase1DbContext`
- Repository implementations
- Database mappings
- PostgreSQL access

This project preserves the existing database schema while centralizing all data access logic.

---

## RulesEngine

Consumes detections and camera health logs produced by any detection source.

Responsibilities include:

- Evaluating configured rules
- Creating Events
- Creating Alerts
- Preventing duplicate processing (idempotency)
- Recording audit information

The Rules Engine is intentionally isolated from the detection pipeline. It never performs object detection itself—it simply evaluates data already stored in the database.

---

## CctvSimulator

The original JSON scenario simulator remains part of the solution.

Although no longer the primary detection source, it continues to provide important capabilities:

- Deterministic Rules Engine testing
- Demonstrations
- Development without requiring video files
- Synthetic data generation
- Database seeding

Keeping the simulator alongside the video processor allows both synthetic and real-world detection sources to use the exact same ingestion pipeline.

---

# Setup

Restore packages:

```bash
dotnet restore
```

Run the database migration scripts, in order:

```bash
psql -d "smart cctv" -f smart_cctv_phase1_schema.sql
psql -d "smart cctv" -f smart_cctv_phase1_5_audit_log.sql
psql -d "smart cctv" -f smart_cctv_phase1_6_detection_ended_at.sql
```

These scripts:

- create the Phase 1 database schema
- add the audit log used by the Rules Engine
- add the `ended_at` column required for segment-based detections

Build the solution:

```bash
dotnet build
```

Run all tests:

```bash
dotnet test
```

---

# Configuration

Each application maintains its own configuration and can be configured independently using:

- User Secrets
- `appsettings.Development.json`
- Environment Variables

For local development:

**Windows PowerShell**

```powershell
$env:DOTNET_ENVIRONMENT="Development"
```

**Linux/macOS**

```bash
export DOTNET_ENVIRONMENT=Development
```

Typical environment variables:

```text
CCTV_VIDEOPROCESSOR__CONNECTIONSTRING
CCTV_RULESENGINE__CONNECTIONSTRING
CCTV_SIMULATOR__CONNECTIONSTRING
```

---

# Database Seeding

If the database does not already contain cameras, zones, mappings and rules, seed it first.

```bash
cd CctvSimulator

dotnet run -- seed
```

The seeder reads:

```text
Seeding/seed_data.json
```

and safely inserts any missing records.

The seeder is idempotent, meaning it can be run multiple times without creating duplicate data.

---

# Running the Video Processor

Process a video file and write detections into PostgreSQL.

```bash
cd CctvVideoProcessor

dotnet run -- path/to/video.mp4 <cameraId>
```

Example:

```bash
dotnet run -- Videos/Entrance.mp4 3
```

The processor will:

- analyse the video
- detect supported object classes
- detect motion
- track objects
- generate an annotated output video
- write detections into the database

---

# Processing Summary

After each video is processed, the application prints a summary of the analysis to the console.

Example:

```text
=============================================================
                SMART CCTV PROCESSING SUMMARY
=============================================================

Video Information
-------------------------------------------------------------
File               : Refihlile2_Movement.mp4
Camera             : 3
Resolution         : 478 x 850
FPS                : 30.0
Frames Processed   : 472

Objects Detected
-------------------------------------------------------------
Persons            : 1
Vehicles           : 0
Bicycles           : 0
Backpacks          : 0
Cell Phones        : 0

Motion Analysis
-------------------------------------------------------------
Motion Detected    : Yes
Motion Segments    : 1

Segment 1
---------
Started            : 07:49:53
Ended              : 07:50:07
Duration           : 14 seconds

Camera Health
-------------------------------------------------------------
Status             : Healthy

Output
-------------------------------------------------------------
Annotated Video    : output/MotionDetected/Refihlile2_Movement_20260728_095238.avi

=============================================================
Processing Complete
=============================================================
```

---

# Output

For every processed video, the processor generates an annotated output video showing YOLO detections and tracking information.

Output files are written to:

```text
output/
    MotionDetected/
    NoMotion/
```

Videos containing at least one motion segment are written to **MotionDetected**, while videos with no detected motion are written to **NoMotion**.

The database receives one detection record per tracked object and one record per motion segment. Event and Alert generation is intentionally handled later by the Rules Engine.

> **Note**
>
> Camera health is currently a placeholder. A status of **Healthy** indicates that the video file was processed successfully without OpenCV read errors. The video processor does not currently write camera health records to `camera_health_logs`; real camera health monitoring (for example, dropped frames or feed timeouts) is planned for a future release.

---

# Database Output

The video processor writes detection data into PostgreSQL through the shared **CctvPhase1.Ingestion** pipeline.

Currently it writes:

- `detections`
  - one row per tracked object
  - one row per motion segment
  - each record includes `detected_at` and `ended_at`

The video processor intentionally does **not** create:

- Events
- Alerts

Those are created by the Rules Engine after evaluating configured security rules.

Camera health monitoring is currently limited to reporting processing success in the console summary and does not yet persist entries to `camera_health_logs`.

---

# Running the Rules Engine

After detections have been written, process them into Events and Alerts.

```bash
cd RulesEngine

dotnet run
```

Because the Rules Engine is idempotent, running it repeatedly does not recreate Events or Alerts that already exist.

---

# Running the JSON Simulator

The original JSON simulator is still included.

Its purpose is no longer to replace video processing, but to provide deterministic synthetic detections for:

- unit testing
- demonstrations
- Rules Engine validation
- testing without requiring video files

Run a scenario:

```bash
cd CctvSimulator

dotnet run -- scenarios/normal_day.json
```

Included scenarios:

| Scenario                   | Purpose                          |
| -------------------------- | -------------------------------- |
| `normal_day.json`          | Normal expected activity         |
| `anomaly_server_room.json` | Demonstrates anomalous behaviour |
| `camera_offline.json`      | Simulates camera health changes  |

---

# Testing

Run every test project:

```bash
dotnet test
```

Current test coverage includes:

- CctvSimulator
- RulesEngine

`CctvVideoProcessor` currently does not have a dedicated automated test project.

---

# Current Capabilities

## Video Processing

- Offline video processing
- YOLOv8 object detection
- Motion detection (MOG2)
- Object tracking
- Motion segmentation
- Annotated video generation

## Data Pipeline

- Shared ingestion contracts
- Detection recording
- PostgreSQL persistence
- Rules evaluation
- Event generation
- Alert generation
- Audit logging

## Simulator

- JSON scenario playback
- Deterministic testing
- Rules Engine validation

## Database

- Shared EF Core data layer
- Repository pattern
- Database seeding

---

# What's Deliberately Not Here

The following capabilities are intentionally outside the scope of the current implementation:

- Live RTSP camera ingestion
- Face recognition
- Person re-identification
- Multi-camera correlation
- Real-time streaming
- Web dashboard
- Authentication and authorization

These are planned future enhancements rather than missing features.

---

# Known Limitations

- Offline video processing only (no RTSP/live streams)
- No person re-identification across videos
- Camera health reporting is currently a placeholder
- Object tracking uses IoU matching only (no motion prediction)
- YOLO input is resized directly to 640×640 instead of letterboxed
- `CctvVideoProcessor` does not yet have a dedicated automated test project

---

# Future Work

Possible future enhancements include:

- Live RTSP camera support
- Multi-camera processing
- ByteTrack or DeepSORT object tracking
- Person re-identification
- Camera health monitoring
- Zone-aware analytics
- Real-time streaming pipeline
- Additional YOLO object classes
- Advanced anomaly detection
- Audio analytics
- Automated testing for `CctvVideoProcessor`
