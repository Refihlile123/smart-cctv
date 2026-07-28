namespace CctvVideoProcessor.Configuration;

public class VideoProcessorOptions
{
    public const string SectionName = "VideoProcessor";

    public string ConnectionString { get; set; } = string.Empty;
    public int MaxDbRetryAttempts { get; set; } = 3;

    // Which camera row (in the `cameras` table) these detections get attributed to.
    public int CameraId { get; set; }

    // Path to the input video file. Can be overridden with a positional command-line arg.
    public string VideoPath { get; set; } = string.Empty;

    // Root folder for annotated output. The final file lands in one of:
    //   {AnnotatedOutputRoot}/MotionDetected/  (a motion segment occurred)
    //   {AnnotatedOutputRoot}/NoMotion/        (no motion, regardless of objects seen)
    public string AnnotatedOutputRoot { get; set; } = "output";

    // .avi (MJPEG) is guaranteed to work with OpenCvSharp's default codecs.
    // .mp4 needs an H.264 encoder available in your OpenCV build — test it
    // before relying on it; if VideoWriter.IsOpened() comes back false for
    // .mp4, fall back to .avi.
    public string AnnotatedVideoExtension { get; set; } = ".avi";

    // How long a gap with no detection is allowed before a segment/track
    // (motion, or a tracked object) is considered "ended" — keeps a brief
    // pause/occlusion from being split into two separate detection rows.
    public double DetectionEndGraceSeconds { get; set; } = 2.0;

    // --- Motion (OpenCV MOG2 background subtraction) — "is anything moving" ---
    // Motion below this many square pixels is treated as noise and ignored.
    public int MinContourArea { get; set; } = 6000;

    // History must be well under your typical clip's frame count, or the
    // model never finishes learning the background.
    public int BackgroundHistory { get; set; } = 120;
    public double BackgroundVarThreshold { get; set; } = 16.0;
    public bool DetectShadows { get; set; } = true;

    // Frames fed to the subtractor to build the background model before any
    // motion detections are emitted.
    public int WarmUpFrames { get; set; } = 60;

    public bool SimulateRealtime { get; set; } = false;

    // --- YOLO object detection (YOLOv8n, COCO 80-class, via OpenCvSharp's Dnn module) ---
    // "what objects are present" — the sole object detector; Haar/face detection has been removed.
    public string YoloModelPath { get; set; } = "Assets/yolov8n.onnx";
    public float YoloConfidenceThreshold { get; set; } = 0.5f;
    public float YoloNmsThreshold { get; set; } = 0.45f;

    // Raw COCO class names YOLO should report on. See CocoClasses.ToDetectionType
    // for how these collapse into the categories we actually store/print
    // (e.g. car/truck/bus/motorcycle -> "vehicle").
    public List<string> YoloClassesOfInterest { get; set; } = new()
    {
        "person", "bicycle", "car", "motorcycle", "bus", "truck", "backpack", "cell phone",
    };

    // How much two boxes must overlap (IoU, 0-1) across consecutive frames to
    // be treated as the same tracked object rather than a new one. Lower =
    // more forgiving of fast motion/detector jitter, but more prone to
    // merging two nearby distinct objects into one track.
    public double ObjectTrackingIouThreshold { get; set; } = 0.3;

    // A tracked object shorter than this is dropped as noise rather than
    // counted (e.g. a duplicate/ghost box from one bad frame). 0.5s at 30fps
    // is ~15 frames — long enough to filter single-frame flickers without
    // eating genuinely brief real detections.
    public double MinObjectTrackDurationSeconds { get; set; } = 0.5;
}
