using System;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class ShapeData
{
    public AreaShape Shape;
    [Header("Circle Cone Ring")]
    public float Radius;       // Untuk Circle, Cone, dan Outer Ring
    [Header("Ring")]
    public float InnerRadius;  // Khusus Ring (batas dalam / MinRange)
    [Header("Box Line ")]
    public Vector2 Size;       // Untuk Box / Line (X = Lebar, Y = Tinggi/Panjang)
    [Header("Cone")]
    public float Angle;        // Khusus Cone (derajat)

    [Header("Custom")]
    [SerializeReference, SubclassSelector]
    public CustomAimShape Custom;
}
public enum AreaShape { None, Point, Circle, Box, Cone, Ring, Custom }
[System.Serializable]
public class Aim_Config
{
    [Header("Batas Jangkauan")]
    public ShapeData AIM;
    [Header("Indikator")]
    public ShapeData Handle;
}

[Serializable]
public abstract class CustomAimShape
{
    // 1. Atur visual (skala, mesh, line renderer, atau sprite khusus)
    public virtual void ApplyVisual(Transform targetTransform) { }

    // 2. Batasi pergerakan Handle jika dipakai sebagai AIM (Outer Boundary)
    public virtual Vector2 ClampOffset(Vector2 normalizedDelta, Vector2 fallbackDir)
        => normalizedDelta;

    // 3. Deteksi target di dalam area jika dipakai sebagai HANDLE (Inner Target)
    public abstract void FindTargets(
        Vector2 center,
        Vector2 direction,
        LayerMask mask,
        int maxTargets,
        List<ITargetable> results);
}