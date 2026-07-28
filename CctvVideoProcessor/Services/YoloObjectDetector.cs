using OpenCvSharp;
using OpenCvSharp.Dnn;

namespace CctvVideoProcessor.Services;

public record YoloDetection(string RawClassName, string DetectionType, float Confidence, Rect Box);

// Runs YOLOv8n (COCO, 80 classes) via OpenCvSharp's Dnn module — no separate
// ONNX Runtime dependency needed, OpenCvSharp4 already ships a DNN backend.
//
// Simplification worth knowing: this resizes frames directly to 640x640
// (not proper letterboxing), so on non-square input (e.g. portrait phone
// video) there's minor aspect-ratio distortion in box coordinates. Detection
// still works well in practice for a nano model; if box precision matters
// later, swap this for letterbox resize + inverse-letterbox box mapping.
public class YoloObjectDetector : IDisposable
{
    private const int InputSize = 640;

    private readonly Net _net;
    private readonly HashSet<string> _classesOfInterest;
    private readonly float _confidenceThreshold;
    private readonly float _nmsThreshold;

    public YoloObjectDetector(string onnxModelPath, IEnumerable<string> rawClassesOfInterest, float confidenceThreshold, float nmsThreshold)
    {
        if (!File.Exists(onnxModelPath))
            throw new FileNotFoundException(
                $"YOLO ONNX model not found: {onnxModelPath}. Export one with 'yolo export model=yolov8n.pt format=onnx' (ultralytics pip package) and place it there.",
                onnxModelPath);

        _net = CvDnn.ReadNetFromOnnx(onnxModelPath)
    ?? throw new InvalidOperationException("Failed to load the YOLO model.");
        _classesOfInterest = new HashSet<string>(rawClassesOfInterest, StringComparer.OrdinalIgnoreCase);
        _confidenceThreshold = confidenceThreshold;
        _nmsThreshold = nmsThreshold;
    }

    public IReadOnlyList<YoloDetection> Detect(Mat frame)
    {
        using var blob = CvDnn.BlobFromImage(frame, 1.0 / 255.0, new Size(InputSize, InputSize),
            new Scalar(0, 0, 0), swapRB: true, crop: false);
        _net.SetInput(blob);
        using var output = _net.Forward();


        using var continuousOutput = output.Clone();
        using var flatOutput = continuousOutput.Reshape(1, (int)continuousOutput.Total());
        var data = new float[flatOutput.Total()];
        flatOutput.GetArray(out data);


        const int numClasses = 80;
        const int numAnchors = 8400;

        var xScale = (float)frame.Width / InputSize;
        var yScale = (float)frame.Height / InputSize;

        var boxes = new List<Rect>();
        var confidences = new List<float>();
        var classIds = new List<int>();

        for (var a = 0; a < numAnchors; a++)
        {
            var bestScore = 0f;
            var bestClass = -1;

            for (var c = 0; c < numClasses; c++)
            {
                var score = data[(4 + c) * numAnchors + a];
                if (score > bestScore)
                {
                    bestScore = score;
                    bestClass = c;
                }
            }

            if (bestScore < _confidenceThreshold || bestClass < 0)
                continue;




            var className = CocoClasses.Names[bestClass];
            if (!_classesOfInterest.Contains(className))
                continue;

            var cx = data[0 * numAnchors + a] * xScale;
            var cy = data[1 * numAnchors + a] * yScale;
            var w = data[2 * numAnchors + a] * xScale;
            var h = data[3 * numAnchors + a] * yScale;

            var x = (int)(cx - w / 2);
            var y = (int)(cy - h / 2);

            boxes.Add(new Rect(x, y, (int)w, (int)h));
            confidences.Add(bestScore);
            classIds.Add(bestClass);
        }

        if (boxes.Count == 0)
            return Array.Empty<YoloDetection>();

        CvDnn.NMSBoxes(boxes, confidences, _confidenceThreshold, _nmsThreshold, out var keepIndices);

        var results = new List<YoloDetection>();
        foreach (var i in keepIndices)
        {
            var rawName = CocoClasses.Names[classIds[i]];
            var detectionType = CocoClasses.ToDetectionType.TryGetValue(rawName, out var mapped) ? mapped : rawName;
            results.Add(new YoloDetection(rawName, detectionType, confidences[i], boxes[i]));
        }

        return results;
    }

    public void Dispose() => _net.Dispose();
}
