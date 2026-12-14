using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace SilverPalaceStudy.Editor
{
    public static class MuninBuilder
    {
        const string Root = "Assets/Studies/SilverPalaceStudy/";
        const string ScenePath = Root + "Scenes/MuninShowcase.unity";
        [Serializable] class Report { public Slot[] materials; }
        [Serializable] class Slot { public string unityName, baseTexture; }

        static T Load<T>(string path) where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>(Root + path) ?? throw new Exception(path);

        static Material MaterialFor(string name, Shader shader)
        {
            var path = Root + "Materials/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat,path);
            }
            mat.shader = shader;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material BuildSlot(Shader shader, Slot slot, int i)
        {
            var mat = MaterialFor(slot.unityName,shader);
            bool hair = i >= 28 && i <= 30, hat = i >= 31 && i <= 33;
            bool cloth = i >= 13 && i <= 16, trim = i >= 17 && i <= 25;
            bool blend = i == 9 || i == 10 || i == 26;
            int mode = i == 31 ? 10 : i == 15 || i == 19 ? 11 : i == 16 ? 12 : i == 23 ? 13 : i == 14 || i == 17 || i == 20 || i == 22 || i == 24 || i == 32 ? 14 : i == 5 ? 9 : i == 0 ? 1 : hair ? 2 : i == 12 ? 3 : i == 27 ? 4 :
                i == 8 ? 5 : i == 9 ? 7 : i == 26 ? 8 : i < 12 || i == 34 ? 6 : 0;
            string atlas = cloth ? "Body01_A" : trim ? "Body01_B" : hair ? "Hair01_A" :
                hat ? "Hat01_A" : i == 27 ? "Socks01_A" : i == 12 ? "Skin01_A" :
                i == 0 ? "Face01_A" : i == 8 ? "Pupil01_A" : null;
            Texture2D Map(string id) => Load<Texture2D>("Textures/Maps/T_MuninDefault_" + atlas + "_" + id + ".png");
            Texture2D Base(string file) => Load<Texture2D>("Textures/Base/" + file);
            bool packed = cloth || hat || i == 27;
            bool normal = packed || hair || trim || i == 8;
            mat.SetTexture("_BaseMap",string.IsNullOrEmpty(slot.baseTexture) ? null : Base(slot.baseTexture));
            mat.SetTexture("_ToonRamp",Base(i == 0 || i == 12 ? "toon3.png" : "toon2.png"));
            mat.SetTexture("_NormalMap",normal ? Map("N") : null);
            mat.SetTexture("_MRA",packed ? Map("MRA") : null);
            mat.SetTexture("_LightMask",atlas == null || i == 8 ? null :
                Map(hair || i == 0 || i == 12 ? "LBMaskPS" : "LBMaskSP"));
            mat.SetTexture("_Detail",hair ? Map("AnisoMaskPS") : i == 0 ? Map("Specular") : i == 8 ? Map("Caustic") : null);
            mat.SetTexture("_Accent",hair ? Map("PromMask") : i == 0 ? Map("DynAO") : null);
            void Set(string key,float value) => mat.SetFloat("_" + key,value);
            Set("Mode",mode);
            Set("Contact",hair ? .38f : .48f);
            Set("NormalStrength",normal ? hair ? .28f : i == 13 ? .85f : .65f : 0);
            Set("PackedWeight",packed ? .72f : 0);
            Set("Metal",i == 20 || i == 22 || i == 24 || i == 32 ? .72f : .05f);
            Set("Rough",trim ? .48f : .68f);
            Set("Specular",hair ? .48f : i == 27 ? .32f : i == 12 ? .055f : .68f);
            Set("Rim",hair ? .55f : i == 0 ? .05f : .31f);
            Set("Exposure",i == 0 || i == 12 ? 1.37f : hair ? .82f : 1.01f);
            Set("Softness",i == 0 || i == 12 ? .34f : .35f);
            Set("Opacity",i == 26 ? .8f : 1);
            Set("Visible",i == 30 ? 0 : 1);
            Set("Cutoff",blend ? .001f : .39f);
            Set("Cull",0);
            Set("AlphaClip",1);
            mat.EnableKeyword("_ALPHATEST_ON");
            Set("Surface",blend ? 1 : 0);
            Set("ZWrite",blend ? 0 : 1);
            Set("SrcBlend",(int)(blend && i != 9 ? BlendMode.SrcAlpha : BlendMode.One));
            Set("DstBlend",(int)(i == 9 ? BlendMode.One : blend ? BlendMode.OneMinusSrcAlpha : BlendMode.Zero));
            if (blend) mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType",blend ? "Transparent" : "TransparentCutout");
            mat.renderQueue = blend ? i == 9 ? 3002 : 3001 : 2450;
            mat.SetShaderPassEnabled("ShadowCaster",!blend);
            return mat;
        }

        [MenuItem("Tools/Silver Palace/Build Showcase")]
        public static void Build()
        {
            if (SceneManager.GetActiveScene().isDirty) throw new Exception("Save the active scene before rebuilding.");
            var shader = Load<Shader>("Shaders/MuninCharacter.shadergraph");
            var report = JsonUtility.FromJson<Report>(File.ReadAllText(Root + "SourceArt/MuninDetective.json"));
            var model = Load<GameObject>("Models/MuninDetective.fbx");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var subject = new GameObject("Munin");
            var rig = (GameObject)PrefabUtility.InstantiatePrefab(model,subject.transform);
            var body = rig.GetComponentInChildren<SkinnedMeshRenderer>();
            var bones = rig.GetComponentsInChildren<Transform>();
            Transform Bone(int id) => bones.First(t => t.name.StartsWith(id.ToString("000") + "_"));
            var head = Bone(15);
            if (Bone(54).position.z > head.position.z) rig.transform.rotation = Quaternion.Euler(0,180,0);
            PrefabUtility.RecordPrefabInstancePropertyModifications(rig.transform);
            var mats = body.sharedMaterials;
            if (mats.Length != 35) throw new Exception("Unexpected submesh count " + mats.Length);
            for (int i=0; i<mats.Length; i++)
            {
                if (!mats[i].name.StartsWith($"Munin_{i:00}_")) throw new Exception("Unexpected slot " + mats[i].name);
                mats[i] = BuildSlot(shader,report.materials[i],i);
            }
            body.sharedMaterials = mats;
            body.updateWhenOffscreen = true;
            PrefabUtility.RecordPrefabInstancePropertyModifications(body);
            PrefabUtility.SaveAsPrefabAssetAndConnect(subject,Root + "Prefabs/Munin.prefab",InteractionMode.AutomatedAction);
            var c = new GameObject("Munin Study").AddComponent<MuninStudyControls>();
            c.subject = subject.transform;
            c.head = head;
            c.headAxis = head.InverseTransformDirection(Vector3.back);
            c.body = body;
            // Straighten each arm on the showcase instance. Leave the imported rest rig untouched.
            void Horizontal(int id, int child)
            {
                var joint = Bone(id);
                Vector3 axis = Vector3.right * Mathf.Sign(joint.position.x);
                joint.rotation = Quaternion.FromToRotation(Bone(child).position - joint.position,axis) * joint.rotation;
                PrefabUtility.RecordPrefabInstancePropertyModifications(joint);
            }
            Horizontal(19,24);
            Horizontal(24,31);
            Horizontal(37,42);
            Horizontal(42,49);
            // Let the two shoulder capes drape over the horizontal sleeves.
            for (int j = 0; j < 10; j++)
            {
                foreach (int id in new[] {254+j,304+j})
                {
                    var flap = Bone(id);
                    var pivot = Bone(id < 304 ? 19 : 37).position;
                    flap.RotateAround(pivot,Vector3.forward,id < 304 ? 28 : -28);
                    flap.position += Vector3.up * .018f + Vector3.forward * Mathf.Sign(flap.position.z - pivot.z) * .012f;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(flap);
                }
            }
            // Relax the upper eyelids and slightly lift the mouth corners.
            void Morph(string suffix, float weight)
            {
                var mesh = body.sharedMesh;
                for (int j = 0; j < mesh.blendShapeCount; j++)
                    if (mesh.GetBlendShapeName(j).EndsWith(suffix)) body.SetBlendShapeWeight(j,weight);
            }
            Morph("口角上げ",39);
            Morph("じと目",12);
            PrefabUtility.RecordPrefabInstancePropertyModifications(body);
            var passes = Load<Shader>("Rendering/MuninPasses.shader");
            var ink = MaterialFor("Ink",passes);
            var fine = MaterialFor("HairInk",passes);
            ink.SetFloat("_Width",.88f);
            ink.SetColor("_Ink",new Color(.27f,.21f,.30f));
            fine.SetFloat("_Width",.88f);
            fine.SetColor("_Ink",new Color(.39f,.31f,.50f));
            var skip = MaterialFor("NoInk",passes);
            skip.SetFloat("_Visible",0);
            var outline = new GameObject("Ink").AddComponent<SkinnedMeshRenderer>();
            outline.transform.SetParent(body.transform,false);
            outline.sharedMesh = body.sharedMesh;
            outline.bones = body.bones;
            outline.rootBone = body.rootBone;
            outline.sharedMaterials = Enumerable.Range(0,35).Select(i =>
                i == 0 || i == 28 || i == 29 || i == 30 ? fine :
                i == 12 || i == 13 || i == 15 || i == 16 || i == 19 || i == 21 || i == 27 || i == 31 ? ink : skip).ToArray();
            outline.shadowCastingMode = ShadowCastingMode.Off;
            for (int j = 0; j < body.sharedMesh.blendShapeCount; j++)
                outline.SetBlendShapeWeight(j,body.GetBlendShapeWeight(j));
            c.outline = outline;
            var fringe = c.gameObject.AddComponent<MuninFringe>();
            fringe.hair = MaterialFor("DepthHair",passes);
            fringe.brim = MaterialFor("DepthHat",passes);
            fringe.hair.SetTexture("_BaseMap",mats[28].GetTexture("_BaseMap"));
            fringe.brim.SetTexture("_BaseMap",mats[31].GetTexture("_BaseMap"));
            c.key = new GameObject("Studio Key").AddComponent<Light>();
            c.key.type = LightType.Directional;
            c.key.color = new Color(1,.912f,.816f);
            c.key.intensity = 1.22f;
            RenderSettings.sun = c.key;
            c.lens = new GameObject("Main Camera").AddComponent<Camera>();
            c.lens.tag = "MainCamera";
            c.lens.clearFlags = CameraClearFlags.SolidColor;
            c.lens.nearClipPlane = .05f;
            c.lens.farClipPlane = 30;
            var data = c.lens.GetUniversalAdditionalCameraData();
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;
            data.renderPostProcessing = true;
            c.lens.allowHDR = true;
            c.lens.allowMSAA = false;
            var volume = c.lens.gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            const string profilePath = Root + "Scenes/MuninStudio.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if (!profile)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile,profilePath);
            }
            if (!profile.TryGet(out Bloom bloom))
            {
                bloom = profile.Add<Bloom>();
                AssetDatabase.AddObjectToAsset(bloom,profile);
            }
            // The shared pipeline defaults to Neutral. Preserve the warm highlights authored here.
            if (!profile.TryGet(out Tonemapping tone))
            {
                tone = profile.Add<Tonemapping>();
                AssetDatabase.AddObjectToAsset(tone,profile);
            }
            tone.mode.Override(TonemappingMode.None);
            EditorUtility.SetDirty(tone);
            bloom.threshold.Override(.88f);
            bloom.intensity.Override(.21f);
            bloom.scatter.Override(.57f);
            bloom.highQualityFiltering.Override(true);
            EditorUtility.SetDirty(bloom);
            EditorUtility.SetDirty(profile);
            volume.sharedProfile = profile;
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Studio gradient";
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.position = new Vector3(0,1.2f,2);
            quad.transform.localScale = Vector3.one * 4;
            var backdrop = quad.GetComponent<MeshRenderer>();
            backdrop.shadowCastingMode = ShadowCastingMode.Off;
            backdrop.sharedMaterial = MaterialFor("Studio",Load<Shader>("Rendering/MuninBackdrop.shader"));
            c.Apply();
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene,ScenePath)) throw new Exception("Scene save failed");
            SceneView.lastActiveSceneView?.LookAt(new Vector3(0,1.33f,0),Quaternion.identity,.55f);
            Capture();
        }

        [MenuItem("Tools/Silver Palace/Capture Study")]
        public static void Capture()
        {
            var c = Object.FindAnyObjectByType<MuninStudyControls>();
            var lens = c.lens;
            var view = c.framing;
            var turn = c.turn;
            var previous = RenderTexture.active;
            var oldTarget = lens.targetTexture;
            var target = RenderTexture.GetTemporary(1320,1260,24,RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB,1);
            var image = new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
            try
            {
                lens.targetTexture = target;
                void Shot(string suffix, MuninStudyControls.Framing frame, float angle)
                {
                    c.framing = frame;
                    c.turn = angle;
                    c.Apply();
                    lens.Render();
                    RenderTexture.active = target;
                    image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);
                    image.Apply();
                    File.WriteAllBytes("Temp/Munin" + suffix + ".png",image.EncodeToPNG());
                }
                foreach (MuninStudyControls.Framing frame in Enum.GetValues(typeof(MuninStudyControls.Framing)))
                    Shot(frame.ToString(),frame,turn);
                Shot("Side",MuninStudyControls.Framing.Half,90);
                Shot("Back",MuninStudyControls.Framing.Half,167);
                Shot("Reverse",MuninStudyControls.Framing.Full,-78);
                var mesh = c.body.sharedMesh;
                var shader = c.body.sharedMaterial.shader;
                File.WriteAllText("Temp/MuninCheck.txt",
                    $"{mesh.subMeshCount} slots, {mesh.blendShapeCount} shapes, {c.body.bones.Length} bones, {c.body.bounds}, {shader.name}\n"
                    + string.Join("\n",ShaderUtil.GetShaderMessages(shader).Select(m => m.message)));
            }
            finally
            {
                lens.targetTexture = oldTarget;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(image);
                c.turn = turn;
                c.framing = view;
                c.Apply();
            }
        }
    }
}