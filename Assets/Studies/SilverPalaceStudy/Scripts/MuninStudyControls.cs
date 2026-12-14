using UnityEngine;

namespace SilverPalaceStudy
{
    [ExecuteAlways]
    public sealed class MuninStudyControls : MonoBehaviour
    {
        public enum Channel { Beauty, Albedo, Normals, Band, MRA, Mask, Detail, Shadow }
        public enum Framing { Portrait, Half, Full }
        public Transform subject, head;
        public SkinnedMeshRenderer body, outline;
        public bool ink = true;
        public Camera lens;
        public Light key;
        public Framing framing = Framing.Full;
        public Channel channel;
        [Range(-180,180)] public float turn = 0;
        [Range(-180,180)] public float azimuth = 41;
        [Range(0,85)] public float elevation = 22;
        [Range(0,1)] public float warmth = .74f;
        [Range(0,2)] public float backLight = 1;
        [Range(0,2)] public float fill = 1;
        [Range(0,100)] public float blink;
        public bool hat = true, rotate;
        public Vector3 headAxis;
        bool showControls;
        MaterialPropertyBlock block;
        int blinkIndex = -1;
        static readonly string[] Views = System.Enum.GetNames(typeof(Framing));
        static readonly string[] Channels = System.Enum.GetNames(typeof(Channel));

        void OnEnable()
        {
            blinkIndex = -1;
            Apply();
        }

        void LateUpdate()
        {
            if (Application.isPlaying && rotate) turn = Mathf.Repeat(turn + Time.deltaTime * 22 + 180, 360) - 180;
            Apply();
        }

        public void Apply()
        {
            if (!subject || !body || !head || !key || !lens) return;
            if (blinkIndex < 0)
            {
                var mesh = body.sharedMesh;
                for (int i = 0; i < mesh.blendShapeCount; i++)
                    if (mesh.GetBlendShapeName(i).EndsWith("まばたき")) { blinkIndex = i; break; }
            }
            subject.localRotation = Quaternion.Euler(0,turn,0);
            key.transform.rotation = Quaternion.Euler(elevation,azimuth,0);
            key.color = Color.Lerp(Color.white,new Color(1,.88f,.765f),warmth);
            bool full = framing == Framing.Full, close = framing == Framing.Portrait;
            float height = close ? 1.456f : 1.25f;
            float span = full ? 1.99f : close ? .735f : 1.223f;
            if (full) span = Mathf.Max(span,1.69f / lens.aspect);
            if (full) height = .90f * span / 1.99f;
            lens.fieldOfView = 13;
            lens.transform.position = new Vector3(0,height,-span / (2 * Mathf.Tan(6.5f * Mathf.Deg2Rad)));
            if (blinkIndex >= 0) body.SetBlendShapeWeight(blinkIndex,blink);
            if (outline)
            {
                outline.enabled = ink && channel == Channel.Beauty;
                if (blinkIndex >= 0) outline.SetBlendShapeWeight(blinkIndex,blink);
            }
            block ??= new MaterialPropertyBlock();
            block.Clear();
            block.SetVector("_HeadForward",head.TransformDirection(headAxis));
            block.SetVector("_MuninStudio",new Vector4(warmth,backLight,fill,1));
            block.SetFloat("_Debug",(float)channel);
            body.SetPropertyBlock(block);
            block.SetFloat("_Visible",hat ? 0 : 1);
            body.SetPropertyBlock(block,30);
            if (outline) outline.SetPropertyBlock(block,30);
            block.SetFloat("_Visible",hat ? 1 : 0);
            if (outline) outline.SetPropertyBlock(block,31);
            for (int i = 31; i <= 33; i++) body.SetPropertyBlock(block,i);
        }

        void OnGUI()
        {
            if (!Application.isPlaying) return;
            if (GUI.Button(new Rect(18,18,138,26),showControls ? "Hide controls" : "Lighting + view"))
                showControls = !showControls;
            if (!showControls) return;
            GUILayout.BeginArea(new Rect(18,50,210,404),GUI.skin.box);
            GUILayout.Label("MUNIN   /   SILVER PALACE");
            framing = (Framing)GUILayout.Toolbar((int)framing,Views);
            GUILayout.Space(8);
            channel = (Channel)GUILayout.SelectionGrid((int)channel,Channels,3);
            GUILayout.Label("Key light");
            azimuth = GUILayout.HorizontalSlider(azimuth,-180,180);
            elevation = GUILayout.HorizontalSlider(elevation,0,85);
            GUILayout.Label("Warmth");
            warmth = GUILayout.HorizontalSlider(warmth,0,1);
            GUILayout.Label("Back light");
            backLight = GUILayout.HorizontalSlider(backLight,0,2);
            GUILayout.Label("Cool fill");
            fill = GUILayout.HorizontalSlider(fill,0,2);
            GUILayout.Label("Turntable");
            turn = GUILayout.HorizontalSlider(turn,-180,180);
            GUILayout.Label("Blink");
            blink = GUILayout.HorizontalSlider(blink,0,100);
            GUILayout.BeginHorizontal();
            hat = GUILayout.Toggle(hat,"Hat");
            ink = GUILayout.Toggle(ink,"Ink");
            rotate = GUILayout.Toggle(rotate,"Rotate");
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }
    }
}
