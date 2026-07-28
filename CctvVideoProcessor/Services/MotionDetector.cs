using OpenCvSharp;
using System;
using System.Drawing;

namespace CctvVideoProcessor.Services;


public class MotionDetector : IDisposable
{
    private readonly BackgroundSubtractorMOG2 _subtractor;
    private readonly Mat _kernel;
    private readonly int _minContourArea;

    public MotionDetector(int history, double varThreshold, bool detectShadows, int minContourArea)
    {
        _subtractor = BackgroundSubtractorMOG2.Create(history, varThreshold, detectShadows);
        _kernel = Cv2.GetStructuringElement(MorphShapes.Ellipse, new OpenCvSharp.Size(5, 5));
        _minContourArea = minContourArea;
    }

    public IReadOnlyList<Rect> Detect(Mat frame)
    {
        using var fgMask = new Mat();
        _subtractor.Apply(frame, fgMask);

        using var cleanMask = new Mat();
        Cv2.Threshold(fgMask, cleanMask, 200, 255, ThresholdTypes.Binary);
        Cv2.MorphologyEx(cleanMask, cleanMask, MorphTypes.Open, _kernel);
        Cv2.Dilate(cleanMask, cleanMask, _kernel, iterations: 2);
        Cv2.FindContours(cleanMask, out var contours, out _,
            RetrievalModes.External, ContourApproximationModes.ApproxSimple);

        var regions = new List<Rect>();
        foreach (var contour in contours)
        {
            if (Cv2.ContourArea(contour) < _minContourArea)
                continue;

            regions.Add(Cv2.BoundingRect(contour));
        }

        return regions;
    }

    public void Dispose()
    {
        _subtractor.Dispose();
        _kernel.Dispose();
    }
}
