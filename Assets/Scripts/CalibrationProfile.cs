using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[Serializable]
public enum FencingDirection
{
    ForwardCentral = 0,
    HighInside = 1, // Quarte (4)      -> high inside
    HighOutside = 2, // Sixte (6)       -> high outside
    LowInside = 3, // Septime (7)     -> low inside
    LowOutside = 4, // Octave (8)      -> low outside
    BackwardLean = 5  // Dodge           -> ONLY trunk-control metric
}

[Serializable]
public class CalibrationSample
{
    public Vector3 handLocal;
    public Vector3 tipLocal;
    public Vector3 headLocal;
    public float tSeconds;    
}


[Serializable]
public class DirectionMeasurement
{
    public FencingDirection direction;
    public bool usedForPlacement;
    public List<CalibrationSample> repetitions = new List<CalibrationSample>();

    public Vector3 handReachMedianLocal;
    public Vector3 tipReachMedianLocal;
    public Vector3 headReachMedianLocal;
    public float handReachMagnitude;
    public float tipReachMagnitude;
    public float headReachMagnitude;
    public int repetitionCount;
}

[Serializable]
public class CalibrationProfile
{
    public int schemaVersion = 1;
    public string subjectId = "";
    public string dateTimeIso = "";
    public string appVersion = "";
    public string units = "meters";

    public Vector3 referenceHeadPosition;
    public Quaternion referenceHeadRotation;
    public Vector3 referenceHandPosition;
    public Vector3 referenceTipPosition;
    public float guardHandDistance;

    public List<DirectionMeasurement> directions = new List<DirectionMeasurement>();

    public void ComputeMedians()
    {
        foreach (var d in directions)
        {
            d.repetitionCount = d.repetitions.Count;

            var handPts = d.repetitions.Select(r => r.handLocal).ToList();
            var tipPts = d.repetitions.Select(r => r.tipLocal).ToList();
            var headPts = d.repetitions.Select(r => r.headLocal).ToList();

            d.handReachMedianLocal = ComponentWiseMedian(handPts);
            d.tipReachMedianLocal = ComponentWiseMedian(tipPts);
            d.headReachMedianLocal = ComponentWiseMedian(headPts);

            d.handReachMagnitude = d.handReachMedianLocal.magnitude;
            d.tipReachMagnitude = d.tipReachMedianLocal.magnitude;
            d.headReachMagnitude = d.headReachMedianLocal.magnitude;
        }
    }

    public DirectionMeasurement Get(FencingDirection dir)
    {
        return directions.FirstOrDefault(d => d.direction == dir);
    }

    public float ForwardTipReach()
    {
        var fwd = Get(FencingDirection.ForwardCentral);
        return fwd != null ? fwd.tipReachMagnitude : 0f;
    }

    public static Vector3 ComponentWiseMedian(List<Vector3> points)
    {
        if (points == null || points.Count == 0) return Vector3.zero;
        float mx = Median(points.Select(p => p.x).ToList());
        float my = Median(points.Select(p => p.y).ToList());
        float mz = Median(points.Select(p => p.z).ToList());
        return new Vector3(mx, my, mz);
    }

    private static float Median(List<float> values)
    {
        if (values == null || values.Count == 0) return 0f;
        values.Sort();
        int n = values.Count;
        if (n % 2 == 1) return values[n / 2];
        return 0.5f * (values[n / 2 - 1] + values[n / 2]);
    }
    
}
