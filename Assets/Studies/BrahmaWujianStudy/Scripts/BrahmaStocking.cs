using System.Collections.Generic;
using UnityEngine;

// Samples horizontal cross-sections of the supplied bare leg. Pulling the original
// stocking mesh down can then follow the calf and ankle without changing its UVs.
internal sealed class BrahmaStocking
{
    const int Angles = 48, Rings = 48;
    readonly SkinnedMeshRenderer surface;
    readonly MeshRenderer cuff;
    readonly MaterialPropertyBlock block = new();
    readonly Texture2D profile;
    readonly Vector4 range, footProjection;
    readonly bool wasEnabled;
    public float Removed { get; private set; }
    public Vector3 Top { get; }
    public Vector3 Foot { get; }

    public BrahmaStocking(SkinnedMeshRenderer sock, SkinnedMeshRenderer leg, MeshCollider pickSurface,
        Transform ankle, Transform toe)
    {
        surface = sock;
        wasEnabled = sock.enabled;
        Mesh sockPose = pickSurface.sharedMesh;
        var filter = pickSurface.gameObject.AddComponent<MeshFilter>();
        filter.sharedMesh = sockPose;
        cuff = pickSurface.gameObject.AddComponent<MeshRenderer>();
        cuff.sharedMaterials = sock.sharedMaterials;
        cuff.shadowCastingMode = sock.shadowCastingMode;
        cuff.receiveShadows = sock.receiveShadows;
        cuff.enabled = false;
        Vector3 axis = Vector3.ProjectOnPlane(toe.position - ankle.position, Vector3.up).normalized;
        var points = sockPose.vertices;
        float bottom = float.PositiveInfinity, top = float.NegativeInfinity;
        float heel = float.PositiveInfinity, tip = float.NegativeInfinity;
        for (int i = 0; i < points.Length; i++)
        {
            var p = sock.transform.TransformPoint(points[i]);
            bottom = Mathf.Min(bottom, p.y);
            top = Mathf.Max(top, p.y);
            heel = Mathf.Min(heel, Vector3.Dot(axis, p));
            tip = Mathf.Max(tip, Vector3.Dot(axis, p));
        }
        float ankleY = Mathf.Max(bottom + .01f, ankle.position.y + .012f);
        var pose = new Mesh();
        leg.BakeMesh(pose);
        var skin = pose.vertices;
        for (int i = 0; i < skin.Length; i++) skin[i] = leg.transform.TransformPoint(skin[i]);
        profile = CreateProfile(skin, pose.triangles, ankleY, top);
        Object.Destroy(pose);
        Top = new Vector3(ankle.position.x, top, ankle.position.z);
        Foot = new Vector3(ankle.position.x, bottom, ankle.position.z);
        range = new Vector4(ankleY, top - ankleY, heel, 1 / Mathf.Max(.001f, tip - heel));
        footProjection = axis;
    }

    static Texture2D CreateProfile(Vector3[] vertices, int[] indices, float low, float high)
    {
        var pixels = new Color[Angles * Rings];
        var edges = new List<Vector2>();
        for (int ring = 0; ring < Rings; ring++)
        {
            float y = Mathf.Lerp(low, high, ring / (Rings - 1f));
            edges.Clear();
            Vector2 min = new(float.MaxValue, float.MaxValue), max = -min;
            for (int i = 0; i < indices.Length; i += 3)
            {
                for (int j = 0; j < 3; j++)
                {
                    Vector3 a = vertices[indices[i + j]], b = vertices[indices[i + (j + 1) % 3]];
                    if ((a.y > y) == (b.y > y)) continue;
                    var p = Vector3.LerpUnclamped(a, b, (y - a.y) / (b.y - a.y));
                    var xz = new Vector2(p.x, p.z);
                    edges.Add(xz);
                    min = Vector2.Min(min, xz);
                    max = Vector2.Max(max, xz);
                }
            }
            Vector2 center = (min + max) * .5f;
            for (int k = 0; k < Angles; k++)
            {
                float a = 2 * Mathf.PI * k / Angles;
                Vector2 dir = new(Mathf.Cos(a), Mathf.Sin(a));
                float radius = 0;
                for (int e = 0; e + 1 < edges.Count; e += 2)
                {
                    Vector2 start = edges[e] - center, span = edges[e + 1] - edges[e];
                    float denominator = Cross(dir, span);
                    if (Mathf.Abs(denominator) < .000001f) continue;
                    float u = Cross(start, dir) / denominator;
                    if (u >= 0 && u <= 1) radius = Mathf.Max(radius, Cross(start, span) / denominator);
                }
                pixels[ring * Angles + k] = new Color(center.x, center.y, radius, 1);
            }
        }
        var texture = new Texture2D(Angles, Rings, TextureFormat.RGBAFloat, false, true)
        {
            name = "Brahma stocking fit", wrapModeU = TextureWrapMode.Repeat,
            wrapModeV = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
        };
        texture.SetPixels(pixels);
        texture.Apply(false, true);
        return texture;
    }

    static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

    public void SetRemoved(float amount)
    {
        amount = Mathf.Clamp01(amount);
        if (Removed == amount) return;
        Removed = amount;
        surface.GetPropertyBlock(block);
        block.SetTexture("_SockProfile", profile);
        block.SetVector("_SockRange", range);
        block.SetVector("_SockForward", footProjection);
        block.SetFloat("_SockRemoved", Removed);
        surface.SetPropertyBlock(block);
        block.SetFloat("_SockCuff", 1);
        cuff.SetPropertyBlock(block);
        surface.enabled = wasEnabled && Removed < 1;
        cuff.enabled = surface.enabled && Removed > 0;
    }

    public void Release()
    {
        if (surface)
        {
            surface.GetPropertyBlock(block);
            block.SetFloat("_SockRemoved", 0);
            block.SetTexture("_SockProfile", Texture2D.blackTexture);
            surface.SetPropertyBlock(block);
            surface.enabled = wasEnabled;
        }
        if (cuff) cuff.enabled = false;
        Object.Destroy(profile);
    }
}
