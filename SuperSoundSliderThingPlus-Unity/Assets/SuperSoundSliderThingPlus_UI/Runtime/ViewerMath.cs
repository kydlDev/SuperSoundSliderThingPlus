// ViewerMath.cs - Pure float math of the 3D viewer: how far the camera stands so the model fits, zoom / ...

using System;

namespace SuperSoundSliderThingPlus.Ui;

/// <summary>
///     Pure float math of the 3D viewer: how far the camera stands so the model fits, zoom / pitch limits, where the
///     camera is for a yaw / pitch. No Unity / Valheim types (unit-tested: ViewerMathTests). Angles in degrees, lengths
///     in metres.
/// </summary>
internal static class ViewerMath
{
    private const float Number0p01 = 0.01f;
    private const double FullTurnDegrees = 360.0;
    private const double HalfTurnDegrees = 180.0;
    private const float Number89 = 89f;
    private const float Number0p5 = 0.5f;
    private const float Number30 = 30f;
    private const float Number179 = 179f;

    private const double Rad = Math.PI / 180.0;

    /// The camera never comes closer to the model's centre than this many bounding-sphere radii (so turning a long
    /// model toward the camera never puts its tip behind the camera).
    internal const float MinDistanceRadii = 1.5f;

    /// Camera distance from the model's centre at zoom 1 for a box of half width `halfWidth` (across the view), half
    /// height `halfHeight` (up the view) and bounding-sphere `radius`, with a vertical field of view and the viewport's
    /// aspect (width /
    /// height);
    /// `margin` = extra room (0.08 = 8 %). Expected outcome: a distance > 0 (bad input: the result for a 0.5 m model in
    /// a square 30 degree view).
    internal static float FitDistance(float halfWidth, float halfHeight, float radius, float verticalFovDeg,
        float aspect, float margin)
    {
        float fov = Or(verticalFovDeg, verticalFovDeg > 1f && verticalFovDeg < Number179, Number30);
        aspect = Or(aspect, aspect > Number0p01, 1f);
        margin = Or(margin, margin >= 0f, 0f);
        radius = Or(radius, radius > 0f, Number0p5);
        halfWidth = Or(halfWidth, halfWidth > 0f, radius);
        halfHeight = Or(halfHeight, halfHeight > 0f, radius);
        double tanV = Math.Tan(fov * 0.5 * Rad);
        double tanH = tanV * aspect;
        double grow = 1.0 + margin;
        double byWidth = halfWidth * grow / tanH;
        double byHeight = halfHeight * grow / tanV;
        double least = radius * MinDistanceRadii;
        return (float)Math.Max(least, Math.Max(byWidth, byHeight));
    }

    /// The value when it is valid and finite (NaN fails every comparison, so it is never valid), else the fallback.
    private static float Or(float value, bool valid, float fallback)
    {
        return valid && !float.IsInfinity(value) ? value : fallback;
    }

    /// Pitch kept within -limit..limit (limit itself 0..89).
    internal static float ClampPitch(float pitch, float limit)
    {
        limit = Math.Max(0f, Math.Min(Number89, float.IsNaN(limit) ? 0f : limit));
        if (float.IsNaN(pitch))
        {
            return 0f;
        }

        return Math.Max(-limit, Math.Min(limit, pitch));
    }

    /// Yaw wrapped into -180..180 (a long drag never grows the number).
    internal static float WrapYaw(float yaw)
    {
        if (float.IsNaN(yaw) || float.IsInfinity(yaw))
        {
            return 0f;
        }

        double y = yaw % 360.0;
        if (y > HalfTurnDegrees)
        {
            y -= FullTurnDegrees;
        }

        if (y <= -HalfTurnDegrees)
        {
            y += FullTurnDegrees;
        }

        return (float)y;
    }

    /// Magnification after `steps` zoom steps (positive = closer) of `factor` each, kept within min..max (min <
    /// =
    /// max is enforced ) .
    internal static float StepZoom(float zoom, float steps, float factor, float min, float max)
    {
        if (!(min > 0f))
        {
            min = Number0p01;
        }

        if (max < min)
        {
            max = min;
        }

        if (!(factor > 1f))
        {
            factor = 1f;
        }

        if (!(zoom > 0f) || float.IsInfinity(zoom))
        {
            zoom = 1f;
        }

        double z = zoom * Math.Pow(factor, float.IsNaN(steps) ? 0f : steps);
        return (float)Math.Max(min, Math.Min(max, z));
    }

    /// Camera position relative to the model's centre for a yaw (turn around the up axis) and pitch (positive = from
    /// above) at `distance`. Yaw 0, pitch 0 = the camera on the -Z side looking toward +Z (the model's front faces the
    /// camera).
    internal static void Orbit(float yawDeg, float pitchDeg, float distance, out float x, out float y, out float z)
    {
        double yaw = yawDeg * Rad;
        double pitch = pitchDeg * Rad;
        double flat = distance * Math.Cos(pitch);
        x = (float)(-flat * Math.Sin(yaw));
        y = (float)(distance * Math.Sin(pitch));
        z = (float)(-flat * Math.Cos(yaw));
    }

    /// The camera's right and up axes (unit vectors in world space) for a yaw / pitch, as Orbit places the camera: the
    /// camera looks at the model, so right stays level and up tilts with the pitch. Yaw 0, pitch 0 = right (1, 0, 0),
    /// up (0, 1, 0).
    internal static ViewAxes CameraAxes(float yawDeg, float pitchDeg)
    {
        double yaw = yawDeg * Rad;
        double pitch = pitchDeg * Rad;
        double sy = Math.Sin(yaw);
        double cy = Math.Cos(yaw);
        double sp = Math.Sin(pitch);
        double cp = Math.Cos(pitch);
        return new ViewAxes((float)cy, 0f, (float)-sy, (float)(sp * sy), (float)cp, (float)(sp * cy));
    }

    /// A vector scaled down so its length is at most `limit` (the direction is kept). Returns whether it had to be
    /// shortened.
    internal static bool ClampLength(ref float x, ref float y, ref float z, float limit)
    {
        if (float.IsNaN(x) || float.IsNaN(y) || float.IsNaN(z))
        {
            x = 0f;
            y = 0f;
            z = 0f;
            return true;
        }

        limit = float.IsNaN(limit) ? 0f : Math.Max(0f, limit);
        double len = Math.Sqrt((double)x * x + (double)y * y + (double)z * z);
        if (len <= limit)
        {
            return false;
        }

        double k = len > 0.0 ? limit / len : 0.0;
        x = (float)(x * k);
        y = (float)(y * k);
        z = (float)(z * k);
        return true;
    }

    /// The camera's right (R) and up (U) unit vectors in world space.
    internal sealed class ViewAxes
    {
        internal ViewAxes(float rx, float ry, float rz, float ux, float uy, float uz)
        {
            Rx = rx;
            Ry = ry;
            Rz = rz;
            Ux = ux;
            Uy = uy;
            Uz = uz;
        }

        internal float Rx { get; }
        internal float Ry { get; }
        internal float Rz { get; }
        internal float Ux { get; }
        internal float Uy { get; }
        internal float Uz { get; }
    }
}
