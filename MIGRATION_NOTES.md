# Migration Notes

This document explains how Smart CCTV's architecture arrived at its current shape. `README.md` describes what the system does today; this file explains _why_ it looks the way it does — what each stage solved, and what limitation pushed the project into the next one.

Four stages:

1. [JSON Scenario Simulator](#1-json-scenario-simulator)
2. [Shared Data Layer](#2-shared-data-layer)
3. [Rules Engine](#3-rules-engine)
4. [Video Processing Pipeline](#4-video-processing-pipeline)

---

## 1. JSON Scenario Simulator

**Problem:** before any real detection logic could be built, the database schema and the downstream consumers of detection data needed to exist and be testable — without depending on having real camera footage or a working computer-vision pipeline first.

**What was built:**

- The initial PostgreSQL schema (`smart_cctv_phase1_schema.sql`): `cameras`, `zones`, `camera_zone_mappings`, `detections`, `camera_health_logs`, `rules`, `events`, `alerts`, `guard_shifts`.
- `CctvSimulator`: reads a JSON scenario file describing a sequence of fake detections and camera health events, and writes them straight to the database on a simulated clock (`ISimulationClock`).
- Three scenario files (`normal_day`, `anomaly_server_room`, `camera_offline`) validated against seeded camera IDs.

**Why this was the right first step:** it let every other piece of the system — schema design, EF Core mapping, later the Rules Engine — be built and tested against realistic-shaped data, before a single line of computer-vision code existed. Decoupling "does the pipeline work" from "does the detector work" let those two very different problems be solved independently.

**Limitation that motivated the next stage:** detection-writing logic (`ISimulatorDbWriter`, later `IDetectionWriter`) and the `DetectionSourceEvent` model lived inside `CctvSimulator` itself. There was no shared contract that a future, non-simulated detection source could plug into — every future data source would have needed to duplicate that logic.

---

## 2. Shared Data Layer

**Problem:** EF Core entities, the `DbContext`, and repository logic were tightly coupled to the simulator project, with no separation between "the database" and "the thing generating data for the database."

**What was built:**

- `CctvPhase1.Data`: extracted as its own project — entities, `CctvPhase1DbContext` (with `IDbContextFactory`, `UseSnakeCaseNamingConvention`, `EnableRetryOnFailure`), and a repository layer (`AlertRepository`, `AuditLogRepository`, `CameraHealthLogRepository`, etc.).
- `audit_log` table added via its own migration script (`smart_cctv_phase1_5_audit_log.sql`), deliberately kept separate from `events` — an audit trail of _processing_, not a duplicate of the domain data itself.
- A detection-source abstraction introduced within the simulator (`IDetectionSource`, `ScenarioDetectionSource`, `DetectionIngestionRunner`) — the first version of the pattern later promoted to its own shared library in Stage 4.

**Why this mattered:** any future project that needed to read or write the same data — a real video processor, a future API, a dashboard — could depend on `CctvPhase1.Data` directly instead of reimplementing data access.

**Limitation that motivated the next stage:** raw detections sitting in a database aren't useful on their own — nothing was interpreting them. A `detections` row meant nothing until something evaluated it against configured rules for that camera's zone and time window.

---

## 3. Rules Engine

**Problem:** detections and camera health logs existed in the database, but nothing turned them into anything actionable. "A detection happened" and "this detection matters" are different claims, and the system could only make the first one.

**What was built:**

- `RulesEngine`: a `DetectionProcessor` → `RuleEvaluator` → `EventService`/`AlertService` pipeline.
- Rule evaluation against camera, zone, and time-window configuration — the same detection could be "expected" in one context and "anomalous" in another.
- Idempotent processing: re-running the engine against already-processed detections doesn't duplicate Events or Alerts.
- Audit logging of what was evaluated and why.

**Why this mattered:** this is the layer that actually makes the system a _security_ system rather than a data-logging exercise — it's what decides whether a detection is worth telling a human about.

**Limitation that motivated the next stage:** everything the Rules Engine had ever evaluated was still synthetic. The entire pipeline — schema, data layer, rules, events, alerts — had never once processed a real frame of video. The JSON simulator had done its job (prove the pipeline works) and had nothing further to prove.

---

## 4. Video Processing Pipeline

**Problem:** replace synthetic, scripted detections with detections derived from actual video, without having to rebuild anything downstream.

This stage happened in several iterations, including a couple of dead ends worth recording honestly:

**4a. Motion detection, one detection per trigger.** `CctvVideoProcessor` was introduced using OpenCV's `BackgroundSubtractorMOG2`, drawing a bounding box around every moving contour and writing a new `detections` row every time motion was (re-)triggered. This worked, but flooded the table — five to ten rows for a single continuous movement, and a naive implementation would have flooded `events`/`alerts` just as badly downstream.

**4b. Motion segments.** Reworked to track continuous motion as a single span with a start and end, closed after a configurable grace period of no motion. This required adding `ended_at` to `detections` (`smart_cctv_phase1_6_detection_ended_at.sql`) so a single row could represent a duration, not just an instant. `IDetectionSource`/`IDetectionWriter`/`DetectionIngestionRunner` — introduced informally in Stage 2 — were extracted into their own shared project, `CctvPhase1.Ingestion`, so both the simulator and the video processor could implement the same contracts. This is also when a background-model "warm-up" period was added, after discovering MOG2 doesn't finish learning the background within short clips if `BackgroundHistory` exceeds the clip's own frame count — a subtle bug that silently fragmented a single walking person into many small boxes for the entire clip.

**4c. Haar cascade face detection — tried and removed.** To get more specific than "motion happened," Haar cascade face detection was added alongside motion, initially drawing a box on every candidate face region. This produced frequent false positives — boxes on backgrounds, torsos, and other non-face regions — even after constraining the search to the head region of a detected person's bounding box. Haar cascade was removed entirely rather than kept as a secondary, less-trusted signal: a detector prone to firing on backgrounds isn't safely usable as an input to a system that turns detections into Alerts.

**4d. YOLOv8 object detection.** Replaced Haar cascade with YOLOv8n (COCO-pretrained), run through OpenCvSharp's DNN module — no extra ONNX Runtime dependency. This gave real object classes (person, vehicle, bicycle, backpack, phone) instead of a single unreliable "face" signal, with substantially fewer false positives.

**4e. Object tracking.** YOLO still detects independently per frame, which meant a person visible for 400 frames would be "detected" 400 times. A lightweight IoU-based tracker (`ObjectTracker`) was added to collapse consecutive-frame detections of the same object into a single tracked instance with its own start/end — the same segment-based storage pattern already proven for motion in stage 4b, generalized to any detection type. A minimum-track-duration filter was added after a real bug: imperfect non-max suppression on YOLO's output occasionally produced a duplicate single-frame "ghost" box for the same person, which the tracker (correctly, given only IoU to go on) counted as a second object. Filtering out sub-half-second tracks fixed it without needing a stricter NMS threshold to carry the whole burden.

**Where this leaves the architecture:** two independent detectors (YOLO for objects, MOG2 for motion) both write through the same shared `CctvPhase1.Ingestion` contracts introduced in 4b, into the same `detections` table, evaluated by the same Rules Engine built in Stage 3, on the same schema (plus one added column) from Stage 1. Nothing downstream of `IDetectionWriter` changed across any of stages 4a–4e — that boundary held up as new detection sources were swapped in and out, which was the entire point of separating it out in Stage 2.

---

## Summary Table

| Stage                        | Primary Question It Answered                                      | Key Artifact                                                                |
| ---------------------------- | ----------------------------------------------------------------- | --------------------------------------------------------------------------- |
| 1. JSON Scenario Simulator   | Does the schema/pipeline shape work at all?                       | `smart_cctv_phase1_schema.sql`, `CctvSimulator`                             |
| 2. Shared Data Layer         | Can data access be reused by future producers?                    | `CctvPhase1.Data`                                                           |
| 3. Rules Engine              | Does a detection matter, given context?                           | `RulesEngine`                                                               |
| 4. Video Processing Pipeline | Can real video replace synthetic data with no downstream changes? | `CctvVideoProcessor`, `CctvPhase1.Ingestion`, YOLOv8, MOG2, `ObjectTracker` |

how about this migration notes?
