namespace CctvVideoProcessor.Services;

// The standard 80 class labels YOLOv8n (COCO-pretrained) outputs, in the
// model's fixed class-index order. This ordering is a property of the model
// itself — don't reorder it.
public static class CocoClasses
{
    public static readonly string[] Names =
    {
        "person", "bicycle", "car", "motorcycle", "airplane", "bus", "train", "truck", "boat",
        "traffic light", "fire hydrant", "stop sign", "parking meter", "bench", "bird", "cat",
        "dog", "horse", "sheep", "cow", "elephant", "bear", "zebra", "giraffe", "backpack",
        "umbrella", "handbag", "tie", "suitcase", "frisbee", "skis", "snowboard", "sports ball",
        "kite", "baseball bat", "baseball glove", "skateboard", "surfboard", "tennis racket",
        "bottle", "wine glass", "cup", "fork", "knife", "spoon", "bowl", "banana", "apple",
        "sandwich", "orange", "broccoli", "carrot", "hot dog", "pizza", "donut", "cake", "chair",
        "couch", "potted plant", "bed", "dining table", "toilet", "tv", "laptop", "mouse",
        "remote", "keyboard", "cell phone", "microwave", "oven", "toaster", "sink", "refrigerator",
        "book", "clock", "vase", "scissors", "teddy bear", "hair drier", "toothbrush",
    };

    // Maps a raw COCO class name to the coarser category we report/store —
    // several COCO classes collapse into one reported "Vehicle" bucket, since
    // for CCTV purposes the distinction between car/truck/bus/motorcycle
    // usually doesn't matter as much as "a vehicle was here".
    public static readonly IReadOnlyDictionary<string, string> ToDetectionType = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["person"] = "person",
        ["bicycle"] = "bicycle",
        ["car"] = "vehicle",
        ["motorcycle"] = "vehicle",
        ["bus"] = "vehicle",
        ["truck"] = "vehicle",
        ["backpack"] = "backpack",
        ["cell phone"] = "phone",
    };
}
