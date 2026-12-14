using UnityEngine;
using UnityEngine.Rendering;

namespace SilverPalaceStudy
{
    [ExecuteAlways, RequireComponent(typeof(MuninStudyControls))]
    public sealed class MuninFringe : MonoBehaviour
    {
        public Material hair, brim;
        MuninStudyControls study;
        RenderTexture depth;
        static readonly int Active = Shader.PropertyToID("_MuninDepthActive");

        void OnEnable()
        {
            study = GetComponent<MuninStudyControls>();
            RenderPipelineManager.beginCameraRendering += Project;
            RenderPipelineManager.endCameraRendering += ResetDepth;
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= Project;
            RenderPipelineManager.endCameraRendering -= ResetDepth;
            Shader.SetGlobalFloat(Active,0);
            if (depth) RenderTexture.ReleaseTemporary(depth);
            depth = null;
        }

        void ResetDepth(ScriptableRenderContext context, Camera camera) => Shader.SetGlobalFloat(Active,0);

        void Project(ScriptableRenderContext context, Camera camera)
        {
            if (!study || !study.body || !hair || !brim || !study.head || !study.key ||
                (camera != study.lens && camera.cameraType != CameraType.SceneView)) return;
            int pass = hair.FindPass("FringeDepth");
            if (pass < 0) return;
            if (!depth)
            {
                depth = RenderTexture.GetTemporary(768,768,0,RenderTextureFormat.RFloat,RenderTextureReadWrite.Linear);
                depth.filterMode = FilterMode.Point;
                depth.wrapMode = TextureWrapMode.Clamp;
            }
            // Head-centred orthographic projection. Store the nearest linear distance with Min blending.
            var view = Matrix4x4.TRS(study.head.position,study.key.transform.rotation,Vector3.one).inverse;
            var projection = Matrix4x4.Translate(Vector3.forward * .5f) * Matrix4x4.Scale(new Vector3(4,4,1)) * view;
            var cmd = CommandBufferPool.Get("Munin / Fringe occlusion");
            cmd.SetRenderTarget(depth);
            cmd.ClearRenderTarget(false,true,Color.white);
            cmd.SetGlobalMatrix("_MuninProjection",projection);
            cmd.DrawRenderer(study.body,hair,28,pass);
            cmd.DrawRenderer(study.body,hair,29,pass);
            if (study.hat) cmd.DrawRenderer(study.body,brim,31,pass);
            else cmd.DrawRenderer(study.body,hair,30,pass);
            cmd.SetGlobalTexture("_MuninDepth",depth);
            cmd.SetGlobalFloat(Active,1);
            context.ExecuteCommandBuffer(cmd);
            CommandBufferPool.Release(cmd);
        }
    }
}
