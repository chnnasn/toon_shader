using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using Object = UnityEngine.Object;

namespace SilverPalaceStudy.Editor
{
    static class MuninDiagnostic
    {
        [MenuItem("Tools/Silver Palace/Validate Showcase")]
        static void Validate()
        {
            var c = Object.FindAnyObjectByType<MuninStudyControls>();
            var body = c.body;
            var mesh = body.sharedMesh;
            var baked = new Mesh();
            var before = c.blink;
            var hat = c.hat;
            var channel = c.channel;
            var turn = c.turn;
            var block = new MaterialPropertyBlock();
            try
            {
                if (body.bones.Any(b => !b) || body.bones.Length != 481 || mesh.blendShapeCount != 64)
                    throw new Exception("Incomplete FBX rig");
                if (body.sharedMaterials.Length != mesh.subMeshCount || mesh.subMeshCount != 35)
                    throw new Exception("Missing materials");
                for (int i = 0; i < mesh.subMeshCount; i++)
                {
                    var m = body.sharedMaterials[i];
                    if (!m || !m.shader.isSupported || ShaderUtil.ShaderHasError(m.shader) ||
                        (i != 26 && !m.GetTexture("_BaseMap")) || !m.GetTexture("_ToonRamp"))
                        throw new Exception("Invalid character material at " + i);
                }
                c.blink = 0;
                c.Apply();
                body.BakeMesh(baked);
                var open = baked.vertices;
                c.blink = 100;
                c.turn += 32;
                c.hat = false;
                c.channel = MuninStudyControls.Channel.Normals;
                c.Apply();
                body.GetPropertyBlock(block,31);
                if (block.GetFloat("_Visible") != 0 || block.GetFloat("_Debug") != 2 || c.outline.enabled)
                    throw new Exception("Hat or debug switch failed");
                body.GetPropertyBlock(block,30);
                if (block.GetFloat("_Visible") != 1) throw new Exception("Missing uncovered fringe");
                body.BakeMesh(baked);
                var closed = baked.vertices;
                float max = 0;
                for (int i = 0; i < closed.Length; i++)
                {
                    if (!(closed[i].sqrMagnitude < 4 && open[i].sqrMagnitude < 4))
                        throw new Exception("Out-of-bounds vertex at " + i);
                    max = Mathf.Max(max, Vector3.Distance(open[i],closed[i]));
                }
                if (!(max > .001f && max < .05f)) throw new Exception("Blink delta " + max);
                File.WriteAllText("Temp/MuninValidation.txt",
                    $"Passed. Vertices {open.Length}, triangles {mesh.triangles.Length/3}, blink {max:F5} m, height {body.bounds.size.y:F3} m");
            }
            finally
            {
                Object.DestroyImmediate(baked);
                c.blink = before;
                c.turn = turn;
                c.hat = hat;
                c.channel = channel;
                c.Apply();
            }
        }
    }
}