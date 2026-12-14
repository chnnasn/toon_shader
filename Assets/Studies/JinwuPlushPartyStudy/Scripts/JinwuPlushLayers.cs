using UnityEngine;

namespace JinwuPlushParty
{
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class JinwuPlushLayers : MonoBehaviour
    {
        [Tooltip("Enable the extra body and accessory fur shells.")]
        public bool showFur = true;
        [SerializeField, HideInInspector] public Transform leftEye, rightEye, head;
        [SerializeField, HideInInspector] public Renderer[] surfaces;
        [SerializeField, HideInInspector] public Renderer[] shells;
        [SerializeField, HideInInspector] public float[] fractions;

        static readonly int Forward = Shader.PropertyToID("_HeadForward");
        static readonly int Layer = Shader.PropertyToID("_Shell");
        MaterialPropertyBlock block;
        Vector3 lastDirection;
        bool applied, lastShowFur;

        void OnEnable() { applied = false; Apply(); }
        void OnValidate() { applied = false; }
        void LateUpdate() => Apply();

        public void Apply()
        {
            if (surfaces == null || shells == null || fractions == null) return;
            Vector3 direction = transform.forward;
            if (leftEye && rightEye && head)
                direction = Vector3.Cross(rightEye.position - leftEye.position,
                    (leftEye.position + rightEye.position) * 0.5f - head.position).normalized;
            if (applied && lastShowFur == showFur && (lastDirection - direction).sqrMagnitude < 0.000001f) return;
            block ??= new MaterialPropertyBlock();
            foreach (var surface in surfaces) Set(surface, direction, 0);
            for (int i = 0; i < Mathf.Min(shells.Length, fractions.Length); i++)
            {
                if (!shells[i]) continue;
                shells[i].enabled = showFur;
                Set(shells[i], direction, fractions[i]);
            }
            applied = true;
            lastDirection = direction;
            lastShowFur = showFur;
        }

        void Set(Renderer target, Vector3 direction, float layer)
        {
            if (!target) return;
            target.GetPropertyBlock(block);
            block.SetVector(Forward, direction);
            block.SetFloat(Layer, layer);
            target.SetPropertyBlock(block);
        }
    }
}
