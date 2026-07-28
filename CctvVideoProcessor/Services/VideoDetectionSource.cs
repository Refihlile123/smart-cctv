using System.Runtime.CompilerServices;
using CctvPhase1.Ingestion.Models;
using CctvPhase1.Ingestion.Services;
using CctvVideoProcessor.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenCvSharp;

namespace CctvVideoProcessor.Services;

// Plugs a video file into the same IDetectionSource -> DetectionIngestionRunner
// -> IDetectionWriter pipeline the simulator uses.
//
// Two independent systems, one responsibility each:
//   - YOLOv8n (COCO), via OpenCvSharp's Dnn module: "what objects are here"
//     (person/vehicle/bicycle/backpack/phone). Per class, an ObjectTracker
//     turns per-frame boxes into a count of distinct objects, each with its
//     own start/end.
//   - MOG2 background subtraction: "is anything moving right now" — tracked
//     as motion segments (start/end/duration), same as before. Motion and
//     object identity are deliberately separate signals: a person standing
//     still is Person=1, Motion=No.
//
// Haar cascade / face detection has been removed entirely — YOLO is now the
// only object detector.
public class VideoDetectionSource : IDetectionSource
{
    private readonly VideoProcessorOptions _options;
    private readonly ILogger<VideoDetectionSource> _logger;

    // Populated during/after StreamAsync — read these from Program.cs once
    // DetectionIngestionRunner.RunAsync has finished enumerating.
    public long FramesProcessed { get; private set; }
    public int VideoWidth { get; private set; }
    public int VideoHeight { get; private set; }
    public double VideoFps { get; private set; }
    public Dictionary<string, int> ObjectCounts { get; } = new();
    public List<DetectionSegment> MotionSegments { get; } = new();
    public string? FinalOutputPath { get; private set; }

    public VideoDetectionSource(IOptions<VideoProcessorOptions> options, ILogger<VideoDetectionSource> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public async IAsyncEnumerable<DetectionSourceEvent> StreamAsync([EnumeratorCancellation] CancellationToken ct)
    {
        if (!File.Exists(_options.VideoPath))
            throw new FileNotFoundException($"Video file not found: {_options.VideoPath}", _options.VideoPath);

        using var capture = new VideoCapture(_options.VideoPath);
        if (!capture.IsOpened())
            throw new InvalidOperationException($"OpenCV could not open video file: {_options.VideoPath}");

        var fps = capture.Fps > 0 ? capture.Fps : 25.0;
        var frameSize = new Size(capture.FrameWidth, capture.FrameHeight);
        VideoWidth = frameSize.Width;
        VideoHeight = frameSize.Height;
        VideoFps = fps;

        _logger.LogInformation("Processing '{Path}' — {Width}x{Height} @ {Fps:F1}fps for camera {CameraId}",
            _options.VideoPath, frameSize.Width, frameSize.Height, fps, _options.CameraId);

        using var motionDetector = new MotionDetector(
            _options.BackgroundHistory, _options.BackgroundVarThreshold, _options.DetectShadows, _options.MinContourArea);

        using var yoloDetector = new YoloObjectDetector(
            _options.YoloModelPath, _options.YoloClassesOfInterest, _options.YoloConfidenceThreshold, _options.YoloNmsThreshold);

        var tempOutputPath = Path.Combine(Path.GetFullPath(_options.AnnotatedOutputRoot), ".processing",
            $"{Guid.NewGuid():N}{_options.AnnotatedVideoExtension}");
        Directory.CreateDirectory(Path.GetDirectoryName(tempOutputPath)!);

        using var writer = CreateWriter(tempOutputPath, fps, frameSize);

        var motionTracker = new SegmentTracker("motion", _options.DetectionEndGraceSeconds);

        // One tracker per reported object category (person/vehicle/bicycle/backpack/phone).
        var objectTrackers = new Dictionary<string, ObjectTracker>(StringComparer.OrdinalIgnoreCase);
        foreach (var rawClass in _options.YoloClassesOfInterest)
        {
            var detectionType = CocoClasses.ToDetectionType.TryGetValue(rawClass, out var mapped) ? mapped : rawClass;
            if (!objectTrackers.ContainsKey(detectionType))
                objectTrackers[detectionType] = new ObjectTracker(detectionType, _options.ObjectTrackingIouThreshold, _options.DetectionEndGraceSeconds, _options.MinObjectTrackDurationSeconds);
        }

        using var frame = new Mat();
        var runStart = DateTime.UtcNow;
        long frameIndex = 0;

        if (_options.WarmUpFrames > 0)
            _logger.LogInformation("Warming up motion background model for the first {WarmUpFrames} frames", _options.WarmUpFrames);

        while (!ct.IsCancellationRequested && capture.Read(frame) && !frame.Empty())
        {
            frameIndex++;
            var isWarmingUp = frameIndex <= _options.WarmUpFrames;

            var posMsec = capture.Get(VideoCaptureProperties.PosMsec);
            var videoTimestamp = posMsec > 0
                ? TimeSpan.FromMilliseconds(posMsec)
                : TimeSpan.FromSeconds(frameIndex / fps);
            var occurredAt = runStart + videoTimestamp;

            // --- Motion: "is anything moving". Still fed to the subtractor during
            // warm-up (needed to build the background model) but never treated as a
            // signal until after. Independent of what YOLO sees. ---
            var motionRegions = motionDetector.Detect(frame);
            motionTracker.Update(motionRegions.Count > 0 && !isWarmingUp, occurredAt);

            // --- Objects: "what is here". Independent of motion/warm-up. ---
            var yoloDetections = yoloDetector.Detect(frame);
            var boxesByType = yoloDetections
                .GroupBy(d => d.DetectionType, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => (IReadOnlyList<Rect>)g.Select(d => d.Box).ToList(), StringComparer.OrdinalIgnoreCase);

            foreach (var (detectionType, tracker) in objectTrackers)
            {
                var boxesThisFrame = boxesByType.TryGetValue(detectionType, out var boxes) ? boxes : Array.Empty<Rect>();
                tracker.Update(boxesThisFrame, occurredAt);
            }

            foreach (var detection in yoloDetections)
            {
                Cv2.Rectangle(frame, detection.Box, new Scalar(255, 165, 0), thickness: 2);
                Cv2.PutText(frame, detection.DetectionType,
                    new Point(detection.Box.X, Math.Max(0, detection.Box.Y - 6)),
                    HersheyFonts.HersheySimplex, 0.5, new Scalar(255, 165, 0), thickness: 1);
            }

            writer?.Write(frame);

            if (_options.SimulateRealtime)
                await Task.Delay(TimeSpan.FromSeconds(1.0 / fps), ct);
        }

        motionTracker.Close();
        MotionSegments.AddRange(motionTracker.Segments);

        var allObjectSegments = new List<DetectionSegment>();
        foreach (var (detectionType, tracker) in objectTrackers)
        {
            tracker.Close();
            ObjectCounts[detectionType] = tracker.UniqueCount;
            allObjectSegments.AddRange(tracker.CompletedSegments);
        }

        writer?.Release();
        FramesProcessed = frameIndex;

        FinalOutputPath = FinalizeOutputFile(tempOutputPath);

        _logger.LogInformation("Finished '{Path}': {FrameCount} frames. Objects: {Counts}. Motion segments: {MotionCount}",
            _options.VideoPath, frameIndex,
            string.Join(", ", ObjectCounts.Select(kv => $"{kv.Key}={kv.Value}")),
            MotionSegments.Count);

        // One DetectionSourceEvent per tracked object instance, plus one per
        // closed motion segment — DetectionIngestionRunner writes each as one
        // `detections` row with a detection_type, start, and end.
        foreach (var segment in allObjectSegments)
        {
            yield return new DetectionSourceEvent(
                DetectionSourceEventKind.Detection, _options.CameraId, segment.StartedAt,
                segment.DetectionType, ConfidenceScore: null, EndedAt: segment.EndedAt);
        }

        foreach (var segment in MotionSegments)
        {
            yield return new DetectionSourceEvent(
                DetectionSourceEventKind.Detection, _options.CameraId, segment.StartedAt,
                segment.DetectionType, ConfidenceScore: null, EndedAt: segment.EndedAt);
        }
    }

    private VideoWriter? CreateWriter(string path, double fps, Size frameSize)
    {
        var fourCc = VideoWriter.FourCC('M', 'J', 'P', 'G');
        var writer = new VideoWriter(path, fourCc, fps, frameSize);

        if (!writer.IsOpened())
        {
            _logger.LogWarning("Could not open annotated output writer at '{Path}' — continuing without an annotated video", path);
            writer.Dispose();
            return null;
        }

        return writer;
    }

    private string FinalizeOutputFile(string tempPath)
    {
        var category = MotionSegments.Count > 0 ? "MotionDetected" : "NoMotion";
        var categoryDir = Path.Combine(Path.GetFullPath(_options.AnnotatedOutputRoot), category);
        Directory.CreateDirectory(categoryDir);

        var baseName = Path.GetFileNameWithoutExtension(_options.VideoPath);
        var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        var finalPath = Path.Combine(categoryDir, $"{baseName}_{timestamp}{_options.AnnotatedVideoExtension}");

        if (File.Exists(tempPath))
        {
            File.Move(tempPath, finalPath, overwrite: true);
        }
        else
        {
            _logger.LogWarning("Expected temp annotated file '{TempPath}' was not found — no annotated video was produced", tempPath);
            return string.Empty;
        }

        return finalPath;
    }
}
