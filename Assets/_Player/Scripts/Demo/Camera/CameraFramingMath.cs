using UnityEngine;




internal static class CameraFramingMath
{
    internal static Vector2 PlanePoint(Vector3 localPoint)
    {
        return new Vector2(localPoint.x, localPoint.z);
    }



    internal static float DampingStep(float deltaTime, float timeConstant)
    {
        // Exponential easing gives the same result for the same tne at 30 or 120fps.
        // Large time steps can't overshoot the target.
        return 1f - Mathf.Exp(-Mathf.Max(0f, deltaTime) / Mathf.Max(0.0001f, timeConstant));
    }



    internal static float RequiredHalfHeight(Bounds bounds, Vector2 viewCenter, float aspect,
        float screenFill, float minimumSize)
    {
        // Includes offsets between the subject bounds and the current camera center... keeps the edges
        // in frame during a damped camera move.
        float halfWidth = Mathf.Abs(bounds.center.x - viewCenter.x) + bounds.extents.x;
        float halfHeight = Mathf.Abs(bounds.center.z - viewCenter.y) + bounds.extents.z;
        float verticalForWidth = halfWidth / Mathf.Max(0.01f, aspect);
        float fit = Mathf.Max(halfHeight, verticalForWidth) / Mathf.Clamp(screenFill, 0.1f, 1f);
        
        return Mathf.Max(minimumSize, fit);
    }
}
