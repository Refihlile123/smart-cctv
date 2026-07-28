namespace CctvVideoProcessor.Configuration;

public class VideoProcessorOptions
{
    public const string SectionName = "VideoProcessor";

    public string ConnectionString { get; set; } = string.Empty;
    public int MaxDbRetryAttempts { get; set; } = 3;

    public int CameraId { get; set; }

    public string VideoPath { get; set; } = string.Empty;

    public string AnnotatedOutputRoot { get; set; } = "output";

    public string AnnotatedVideoExtension { get; set; } = ".avi";

    public double DetectionEndGraceSeconds { get; set; } = 2.0;

    public int MinContourArea { get; set; } = 6000;

    public int BackgroundHistory { get; set; } = 120;
    public double BackgroundVarThreshold { get; set; } = 16.0;
    public bool DetectShadows { get; set; } = true;

    public int WarmUpFrames { get; set; } = 60;

    public bool SimulateRealtime { get; set; } = false;

    public string YoloModelPath { get; set; } = "Assets/yolov8n.onnx";
    public float YoloConfidenceThreshold { get; set; } = 0.5f;
    public float YoloNmsThreshold { get; set; } = 0.45f;

    public List<string> YoloClassesOfInterest { get; set; } = new()
    {
        "person", "bicycle", "car", "motorcycle", "bus", "truck", "backpack", "cell phone",
    };

    public double ObjectTrackingIouThreshold { get; set; } = 0.3;

    public double MinObjectTrackDurationSeconds { get; set; } = 0.5;
}
