using System;
using UnityEngine;

namespace Raum.Sdk
{
    /// <summary>The pure maths of Position Value (shared by the runtime, the Inspector preview and the Check tab).</summary>
    public static class PositionValueMath
    {
        /// <summary>Exit hysteresis in world metres.</summary>
        public const float ExitMargin = 0.02f;

        /// <summary>Box: the point in 0..1 per axis along the box edges (unclamped; NaN when the matrix is singular).</summary>
        public static Vector3 BoxNormalized(Matrix4x4 worldToLocal, Vector3 center, Vector3 size, Vector3 worldPoint)
        {
            var local = worldToLocal.MultiplyPoint3x4(worldPoint) - center;
            return new Vector3(_axis(local.x, size.x), _axis(local.y, size.y), _axis(local.z, size.z));
        }

        private static float _axis(float local, float size)
        {
            var s = Mathf.Abs(size);
            return s < 1e-6f ? float.NaN : (local + s * 0.5f) / s;
        }

        /// <summary>Box: inside when every axis is in [-margin, 1 + margin] (margin 0 = the enter test). NaN = outside.</summary>
        public static bool BoxInside(Vector3 n, Vector3 margin)
        {
            return _in(n.x, margin.x) && _in(n.y, margin.y) && _in(n.z, margin.z);
        }

        private static bool _in(float v, float m) => !float.IsNaN(v) && v >= -m && v <= 1f + m;

        /// <summary>Box: the normalized exit margin per axis for ExitMargin metres in the world.</summary>
        public static Vector3 BoxMargin(Vector3 size, Vector3 lossyScale)
        {
            return new Vector3(
                ExitMargin / Mathf.Max(1e-4f, Mathf.Abs(size.x * lossyScale.x)),
                ExitMargin / Mathf.Max(1e-4f, Mathf.Abs(size.y * lossyScale.y)),
                ExitMargin / Mathf.Max(1e-4f, Mathf.Abs(size.z * lossyScale.z)));
        }

        /// <summary>Distance in metres from the point to origin (Point) or to the segment origin..origin+up*lineLength (Line).</summary>
        public static float DistanceToVolume(Vector3 origin, Vector3 up, PositionDistanceTo to, float lineLength, Vector3 worldPoint)
        {
            if (to == PositionDistanceTo.Point || lineLength <= 0f) return Vector3.Distance(origin, worldPoint);
            var dir = up.sqrMagnitude > 1e-12f ? up.normalized : Vector3.up;
            var t = Mathf.Clamp(Vector3.Dot(worldPoint - origin, dir), 0f, lineLength);
            return Vector3.Distance(origin + dir * t, worldPoint);
        }

        /// <summary>Distance → 0..1 between min and max (clamped; max ≤ min → 0).</summary>
        public static float NormalizeDistance(float d, float min, float max)
        {
            return max - min > 1e-6f ? Mathf.Clamp01((d - min) / (max - min)) : 0f;
        }

        /// <summary>Clamped 0..1 → dead zone → curve → Value At Start … Value At End.</summary>
        public static float Map(PositionAxis axis, float normalized01)
        {
            var n = Mathf.Clamp01(normalized01);
            var dz = Mathf.Clamp(axis.deadZone, 0f, 0.2f);
            if (dz > 0f) n = Mathf.Clamp01((n - dz) / (1f - 2f * dz));
            var s = axis.valueAtStart;
            var e = axis.valueAtEnd;
            if (axis.curve == PositionCurve.Exponential && s > 0f && e > 0f)
                return (float)(s * Math.Pow(e / (double)s, n));
            return s + (e - s) * n;
        }

        /// <summary>True when the axis asks for Exponential but a value is ≤ 0 (the runtime falls back to Linear).</summary>
        public static bool ExponentialInvalid(PositionAxis axis) =>
            axis.curve == PositionCurve.Exponential && (axis.valueAtStart <= 0f || axis.valueAtEnd <= 0f);

        /// <summary>One smoothing step toward target, frame-rate independent (time constant seconds; ≤ 0 = jump).</summary>
        public static float Smooth(float current, float target, float seconds, float dt)
        {
            if (seconds <= 0f) return target;
            var k = 1f - Mathf.Exp(-Mathf.Max(0f, dt) / seconds);
            var next = current + (target - current) * k;
            return Mathf.Abs(target - next) <= 1e-6f * Mathf.Max(1f, Mathf.Abs(target)) ? target : next;
        }

        /// <summary>Rounded to digits (−1 = unchanged), midpoint away from zero (as Value Formula).</summary>
        public static float Round(float v, int digits)
        {
            if (digits < 0) return v;
            return (float)Math.Round(v, Math.Min(digits, 6), MidpointRounding.AwayFromZero);
        }
    }
}
