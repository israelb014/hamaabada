using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Hamaabada.EditorTools
{
    /// Import rules: models get the axis conversion baked and their materials swapped for the shared ones in Assets/Materials;
    /// normal and mask maps get the right type; Android textures are capped to keep the APK small.
    public class Importers : AssetPostprocessor
    {
        void OnPreprocessModel()
        {
            if (!assetPath.Contains("/Models/")) return;
            var m = (ModelImporter)assetImporter;
            m.bakeAxisConversion = true;
            m.importAnimation = false; m.importCameras = false; m.importLights = false; m.importBlendShapes = false;
            m.animationType = ModelImporterAnimationType.None;
            m.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            m.isReadable = assetPath.Contains("/Resources/Models/");
            m.importNormals = ModelImporterNormals.Import;
            m.generateSecondaryUV = assetPath.Contains("/Decor/") || Path.GetFileNameWithoutExtension(assetPath) is "bench" or "monitor" or "shelf_unit" or "bench_psu" or "keyboard_mouse";
            m.meshCompression = ModelImporterMeshCompression.Off;
        }

        void OnPostprocessModel(GameObject g)
        {
            if (!assetPath.Contains("/Models/")) return;
            // The FBX root carries the Z-up to Y-up turn; bake it into the children (and the root mesh) so that every
            // model's root is identity and parts can be parented to slots of other models without double rotation.
            foreach (var t in new[] { g.transform }.Concat(g.transform.Cast<Transform>().Where(c => Quaternion.Angle(c.localRotation, Quaternion.Euler(90, 0, 0)) < 1 || Quaternion.Angle(c.localRotation, Quaternion.Euler(-90, 0, 0)) < 1).Where(_ => assetPath.Contains("/Decor/"))))
                BakeRotation(t);
            foreach (var r in g.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string n = mats[i].name.Split('.')[0];
                    var shared = AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Materials/" + n + ".mat");
                    if (shared != null) mats[i] = shared;
                    else Debug.LogWarning("MATERIAL MISSING " + n + " in " + assetPath);
                }
                r.sharedMaterials = mats;
            }
        }

        static void BakeRotation(Transform root)
        {
            var R = root.localRotation;
            if (Quaternion.Angle(R, Quaternion.identity) < .01f) return;
            var mf = root.GetComponent<MeshFilter>();
            if (mf && mf.sharedMesh)
            {
                var m = mf.sharedMesh;
                var v = m.vertices; var n = m.normals; var tg = m.tangents;
                for (int i = 0; i < v.Length; i++) v[i] = R * v[i];
                for (int i = 0; i < n.Length; i++) n[i] = R * n[i];
                for (int i = 0; i < tg.Length; i++) { var x = R * new Vector3(tg[i].x, tg[i].y, tg[i].z); tg[i] = new Vector4(x.x, x.y, x.z, tg[i].w); }
                m.vertices = v; m.normals = n; if (tg.Length > 0) m.tangents = tg; m.RecalculateBounds();
            }
            Fix(root, R);
            root.localRotation = Quaternion.identity;
        }

        /// Meshes keep their world turn; empties (slots, hinges) are converted into the Unity frame and their children follow.
        static void Fix(Transform parent, Quaternion R)
        {
            var inv = Quaternion.Inverse(R);
            foreach (Transform c in parent)
            {
                c.localPosition = R * c.localPosition;
                if (c.GetComponent<MeshFilter>()) c.localRotation = R * c.localRotation;
                else { c.localRotation = R * c.localRotation * inv; Fix(c, R); }
            }
        }

        void OnPreprocessTexture()
        {
            var t = (TextureImporter)assetImporter;
            string file = Path.GetFileNameWithoutExtension(assetPath);
            bool art = assetPath.StartsWith("Assets/Art/");
            if (art)
            {
                if (file.Contains("normal")) { t.textureType = TextureImporterType.NormalMap; }
                else if (file.Contains("mask")) { t.sRGBTexture = false; }
                t.mipmapEnabled = true; t.anisoLevel = 4;
                t.maxTextureSize = assetPath.Contains("/Decor/") ? 1024 : 2048;   // room props are never seen from up close
                var a = t.GetPlatformTextureSettings("Android");
                a.overridden = true; a.maxTextureSize = assetPath.Contains("/Decor/") ? 512 : 1024; a.format = TextureImporterFormat.ASTC_6x6;
                t.SetPlatformTextureSettings(a);
            }
            if (assetPath.StartsWith("Assets/Resources/UI/cursors"))
            {
                t.textureType = TextureImporterType.Cursor; t.mipmapEnabled = false; t.alphaIsTransparency = true; t.isReadable = true;
                t.textureCompression = TextureImporterCompression.Uncompressed;
            }
            else if (assetPath.StartsWith("Assets/Resources/UI"))
            {
                t.textureType = TextureImporterType.Sprite; t.mipmapEnabled = false; t.alphaIsTransparency = true;
                t.spriteImportMode = SpriteImportMode.Single;
                t.textureCompression = TextureImporterCompression.Uncompressed;
                if (file.StartsWith("round") || file == "pill" || file == "shadow")
                {
                    var s = new TextureImporterSettings(); t.ReadTextureSettings(s);
                    s.spriteMeshType = SpriteMeshType.FullRect; t.SetTextureSettings(s);
                    int b = file == "round8" ? 11 : file == "round16" || file == "round16_line" ? 20 : file == "shadow" ? 44 : file == "pill" ? 63 : 40;
                    t.spriteBorder = new Vector4(b, b, b, b);
                }
            }
            if (assetPath.StartsWith("Assets/Resources/Icons") || assetPath.StartsWith("Assets/Art/Icon"))
            {
                t.textureCompression = TextureImporterCompression.Uncompressed; t.mipmapEnabled = false;
            }
        }

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/Resources/Audio/")) return;
            var a = (AudioImporter)assetImporter;
            bool music = Path.GetFileName(assetPath).StartsWith("m_");
            var s = a.defaultSampleSettings;
            s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = music ? .5f : .7f;
            s.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            a.defaultSampleSettings = s;
            a.forceToMono = !music;
        }
    }
}
