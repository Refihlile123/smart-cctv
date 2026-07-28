using OpenCvSharp;

namespace CctvVideoProcessor.Services;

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

        
        foreach (var box in unmatched)
        {
            _activeTracks.Add(new Track { LastBox = box, StartedAt = occurredAt, LastSeenAt = occurredAt });
        }
    }

    
    public void Close()
    {
        foreach (var track in _activeTracks)
            CompleteTrack(track);

        _activeTracks.Clear();
    }

    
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
