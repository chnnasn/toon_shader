using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

[DisallowMultipleComponent, DefaultExecutionOrder(50)]
public sealed class BrahmaWardrobe : MonoBehaviour
{
    public Transform casualForm, knitForm;
    public RenderPipelineAsset studyPipeline;

    enum Part { None, LeftSock, RightSock, Outfit, Headphones }
    readonly List<(MeshCollider collider, Part part)> targets = new();
    readonly List<Mesh> hitMeshes = new();
    Camera view;
    BrahmaStocking left, right, held;
    SkinnedMeshRenderer headphones;
    Vector3 casualPosition, knitPosition, cameraPosition;
    Quaternion cameraRotation;
    RenderPipelineAsset previousPipeline;
    bool changedPipeline, knit, ready, hadHeadphones, casualActive, knitActive;
    Part pressed;
    Vector2 press;
    float initial, dragDistance;
    Font font;
    GUIStyle hintStyle;

    void OnEnable()
    {
        if (!casualForm || !knitForm) return;
        var pipeline = GetComponent<BrahmaWujianPipeline>();
        view = pipeline.studyCamera;
        if (!view) return;
        casualPosition = casualForm.position;
        knitPosition = knitForm.position;
        casualActive = casualForm.gameObject.activeSelf;
        knitActive = knitForm.gameObject.activeSelf;
        cameraPosition = view.transform.position;
        cameraRotation = view.transform.rotation;
        previousPipeline = QualitySettings.renderPipeline;
        changedPipeline = studyPipeline && GraphicsSettings.currentRenderPipeline != studyPipeline;
        if (changedPipeline) QualitySettings.renderPipeline = studyPipeline;
        casualForm.position = new Vector3(0, casualPosition.y, casualPosition.z);
        knitForm.position = new Vector3(0, knitPosition.y, knitPosition.z);
        var casual = Parts(casualForm);
        var sweater = Parts(knitForm);
        left = MakeStocking(casual["clothes03"], casual["body03"], "L", Part.LeftSock);
        right = MakeStocking(casual["clothes01"], casual["body02"], "R", Part.RightSock);
        headphones = casual["clothes02"];
        hadHeadphones = headphones.enabled;
        AddTarget(headphones, Part.Headphones);
        AddTarget(casual["body01"], Part.Outfit, 1);
        AddTarget(sweater["clothes01"], Part.Outfit);
        pipeline.Rebuild();
        view.transform.position = new Vector3(0, .94f, -4.38f);
        view.transform.LookAt(new Vector3(0, .86f, -.12f));
        ready = true;
        ShowForm(false);
    }

    static Dictionary<string, SkinnedMeshRenderer> Parts(Transform root)
    {
        var parts = new Dictionary<string, SkinnedMeshRenderer>();
        foreach (var r in root.GetComponentsInChildren<SkinnedMeshRenderer>(true)) parts[r.name] = r;
        return parts;
    }

    BrahmaStocking MakeStocking(SkinnedMeshRenderer sock, SkinnedMeshRenderer leg, string side, Part part)
    {
        var ankle = System.Array.Find(sock.bones, b => b && b.name == "Bip001 " + side + " Foot");
        var toe = System.Array.Find(leg.bones, b => b && b.name == "Bip001 " + side + " Toe0");
        return new BrahmaStocking(sock, leg, AddTarget(sock, part), ankle, toe);
    }

    MeshCollider AddTarget(SkinnedMeshRenderer renderer, Part part, int slot = -1)
    {
        // The supplied poses are static. A baked pick surface continues to receive
        // upward drags when the corresponding sock or headphones are hidden.
        var mesh = new Mesh { name = part + " pick mesh" };
        renderer.BakeMesh(mesh);
        if (slot >= 0)
        {
            var indices = mesh.GetTriangles(slot);
            mesh.subMeshCount = 1;
            mesh.SetTriangles(indices, 0);
        }
        var obj = new GameObject(part + " pick surface") { layer = 2 };
        obj.transform.SetParent(renderer.transform, false);
        var collider = obj.AddComponent<MeshCollider>();
        collider.sharedMesh = mesh;
        targets.Add((collider, part));
        hitMeshes.Add(mesh);
        return collider;
    }

    void ShowForm(bool useKnit)
    {
        knit = useKnit;
        casualForm.gameObject.SetActive(!knit);
        knitForm.gameObject.SetActive(knit);
        Physics.SyncTransforms();
    }

    Part Pick(Vector2 pointer)
    {
        var ray = view.ScreenPointToRay(pointer);
        float nearest = view.farClipPlane;
        var hitPart = Part.None;
        foreach (var target in targets)
            if (target.collider.gameObject.activeInHierarchy && target.collider.Raycast(ray, out var hit, nearest))
            {
                nearest = hit.distance;
                hitPart = target.part;
            }
        return hitPart;
    }

    void Update()
    {
        if (!ready || Mouse.current == null) return;
        var mouse = Mouse.current;
        Vector2 pointer = mouse.position.ReadValue();
        if (mouse.leftButton.wasPressedThisFrame)
        {
            pressed = Pick(pointer);
            press = pointer;
            held = pressed == Part.LeftSock ? left : pressed == Part.RightSock ? right : null;
            if (held != null)
            {
                initial = held.Removed;
                dragDistance = Mathf.Max(18, view.WorldToScreenPoint(held.Top).y - view.WorldToScreenPoint(held.Foot).y);
            }
        }
        if (held != null && (mouse.leftButton.isPressed || mouse.leftButton.wasReleasedThisFrame))
        {
            float dy = press.y - pointer.y;
            // The foot is near the viewport edge. A grab near the toes must still
            // be able to complete the pull before the pointer leaves the Game view.
            float available = dy >= 0 ? press.y - view.pixelRect.yMin : view.pixelRect.yMax - press.y;
            float travel = Mathf.Min(dragDistance, Mathf.Max(12, available - 5));
            held.SetRemoved(initial + dy / travel);
        }
        if (mouse.leftButton.wasReleasedThisFrame)
        {
            if (held == null && (pointer - press).sqrMagnitude <= 36 && Pick(pointer) == pressed)
            {
                if (pressed == Part.Outfit) ShowForm(!knit);
                if (pressed == Part.Headphones) headphones.enabled = !headphones.enabled;
            }
            held = null;
            pressed = Part.None;
        }
        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
        {
            held = null;
            pressed = Part.None;
            left.SetRemoved(0);
            right.SetRemoved(0);
            headphones.enabled = hadHeadphones;
            ShowForm(false);
        }
    }

    void OnApplicationFocus(bool focus)
    {
        if (!focus) { held = null; pressed = Part.None; }
    }

    void OnGUI()
    {
        if (!ready) return;
        if (hintStyle == null)
        {
            font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "PingFang SC", "Arial" }, 15);
            hintStyle = new GUIStyle(GUI.skin.label) { font = font, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        }
        string hint = knit ? "点击针织衫切回 T 恤装" : "按住袜子下拖脱下，上拖穿回   ·   点击上衣换装   ·   点击耳机摘戴";
        if (held != null) hint = held == left ? "左袜" : "右袜";
        var bar = new Rect(0, Screen.height - 36, Screen.width, 36);
        Color saved = GUI.color;
        GUI.color = new Color(.04f,.065f,.10f,.65f);
        GUI.DrawTexture(bar, Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.Label(bar, hint + "     R  复原", hintStyle);
        GUI.color = saved;
    }

    void OnDisable()
    {
        held = null;
        pressed = Part.None;
        if (!ready) return;
        left.Release();
        right.Release();
        foreach (var target in targets) if (target.collider) Destroy(target.collider.gameObject);
        foreach (var mesh in hitMeshes) Destroy(mesh);
        targets.Clear();
        hitMeshes.Clear();
        if (headphones) headphones.enabled = hadHeadphones;
        if (casualForm) { casualForm.position = casualPosition; casualForm.gameObject.SetActive(casualActive); }
        if (knitForm) { knitForm.position = knitPosition; knitForm.gameObject.SetActive(knitActive); }
        if (view) view.transform.SetPositionAndRotation(cameraPosition, cameraRotation);
        if (changedPipeline && QualitySettings.renderPipeline == studyPipeline) QualitySettings.renderPipeline = previousPipeline;
        if (font) Destroy(font);
        hintStyle = null;
        ready = false;
    }
}
