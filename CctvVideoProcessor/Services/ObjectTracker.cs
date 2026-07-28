using OpenCvSharp;

namespace CctvVideoProcessor.Services;

// Tracks multiple simultaneous instances of one detection type (e.g. all
// "person" boxes across the video) and turns them into a count of *distinct*
// objects plus one DetectionSegment (start/end) per object — not one row per
// frame. This is a simple greedy IoU tracker, not a full ML tracker (no
// motion prediction/Kalman filtering): each frame, existing tracks are
// matched to the closest-overlapping new detection; anything left over either
// extends an existing track or starts a new one.
public class ObjectTracker
{
    private class Track
    {
        public Rect LastBox;
        public DateTime StartedAt;
        public DateTime LastSeenAt;
    }

    private readonly string _detectionType;
    private readonly double _iouMatchThreshold;
    private readonly double _graceSeconds;
    private readonly double _minDurationSeconds;
    private readonly List<Track> _activeTracks = new();

    public List<DetectionSegment> CompletedSegments { get; } = new();

    // Total distinct objects seen: already-finalized tracks plus whatever's
    // still active (finalize with Close() once the video ends).
    public int UniqueCount => CompletedSegments.Count + _activeTracks.Count;

    public ObjectTracker(string detectionType, double iouMatchThreshold, double graceSeconds, double minDurationSeconds = 0.5)
    {
        _detectionType = detectionType;
        _iouMatchThreshold = iouMatchThreshold;
        _graceSeconds = graceSeconds;
        _minDurationSeconds = minDurationSeconds;
    }

    public void Update(IReadOnlyList<Rect> detectionsThisFrame, DateTime occurredAt)
    {
        // Retire tracks that haven't been seen in a while.
        for (var i = _activeTracks.Count - 1; i >= 0; i--)
        {
            if ((occurredAt - _activeTracks[i].LastSeenAt).TotalSeconds > _graceSeconds)
            {
                CompleteTrack(_activeTracks[i]);
                _activeTracks.RemoveAt(i);
            }
        }

        var unmatched = new List<Rect>(detectionsThisFrame);

        foreach (var track in _activeTracks)
        {
            var bestIou = 0.0;
            var bestIndex = -1;

            for (var i = 0; i < unmatched.Count; i++)
            {
                var iou = ComputeIoU(track.LastBox, unmatched[i]);
                if (iou > bestIou)
                {
                    bestIou = iou;
                    bestIndex = i;
                }
            }

            if (bestIndex >= 0 && bestIou >= _iouMatchThreshold)
            {
                track.LastBox = unmatched[bestIndex];
                track.LastSeenAt = occurredAt;
                unmatched.RemoveAt(bestIndex);
            }
        }

        // Anything left over didn't match an existing track — a new object.
        foreach (var box in unmatched)
        {
            _activeTracks.Add(new Track { LastBox = box, StartedAt = occurredAt, LastSeenAt = occurredAt });
        }
    }

    // Flush any still-active tracks at end-of-video.
    public void Close()
    {
        foreach (var track in _activeTracks)
            CompleteTrack(track);

        _activeTracks.Clear();
    }

    // A track shorter than _minDurationSeconds is treated as sensor/detector
    // noise (a single stray frame, e.g. a duplicate NMS box or one bad frame)
    // rather than a real object — it's dropped instead of counted.
    private void CompleteTrack(Track track)
    {
        var duration = (track.LastSeenAt - track.StartedAt).TotalSeconds;
        if (duration >= _minDurationSeconds)
            CompletedSegments.Add(new DetectionSegment(_detectionType, track.StartedAt, track.LastSeenAt));
    }

    private static double ComputeIoU(Rect a, Rect b)
    {
        var intersection = a.Intersect(b);
        if (intersection.Width <= 0 || intersection.Height <= 0)
            return 0;

        var interArea = (double)intersection.Width * intersection.Height;
        var unionArea = (double)a.Width * a.Height + (double)b.Width * b.Height - interArea;

        return unionArea <= 0 ? 0 : interArea / unionArea;
    }
}
