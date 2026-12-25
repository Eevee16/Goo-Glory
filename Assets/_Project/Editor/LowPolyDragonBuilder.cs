using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

namespace GooGlory.EditorTools
{
    public static class LowPolyDragonBuilder
    {
        const string MatDir = "Assets/_Project/Materials/DragonPreview";
        const string SceneDir = "Assets/_Project/Scenes";
        const string ScenePath = SceneDir + "/DragonPreview.unity";

        [MenuItem("GooGlory/Build Dragon (Preview Scene)")]
        public static void BuildPreviewScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var dragon = BuildDragonGameObject("Boss");
            dragon.transform.position = new Vector3(0f, 0f, 0f);

            // orbit rig so the dragon is framed on load
            var camGo = Camera.main != null ? Camera.main.gameObject : null;
            if (camGo != null)
            {
                camGo.transform.position = new Vector3(6f, 5f, -8f);
                camGo.transform.LookAt(new Vector3(0f, 2.5f, 0f));
            }

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"Built {ScenePath}. Dragon materials live in {MatDir}.");
        }

        public static GameObject BuildDragonGameObject(string name = "LowPolyRedDragon")
        {
            var root = new GameObject(name);

            // Materials (richer terracotta tone, metallic scales, glowing core)
            var matBody = GetMat("Dragon_Body", new Color(0.88f, 0.32f, 0.10f), metallic: 0.2f, smoothness: 0.4f);
            var matUnder = GetMat("Dragon_Under", new Color(0.95f, 0.58f, 0.30f), smoothness: 0.3f);
            var matDark = GetMat("Dragon_Dark", new Color(0.52f, 0.16f, 0.06f), smoothness: 0.5f);
            var matGold = GetMat("Dragon_Gold", new Color(0.92f, 0.72f, 0.15f), metallic: 0.9f, smoothness: 0.7f); // Rich Gold Trim
            var matWing = GetMat("Dragon_Wing", new Color(0.58f, 0.20f, 0.08f), smoothness: 0.3f);       // Wing Membrane
            var matEye = GetMat("Dragon_Eye", new Color(1f, 0.95f, 0.2f), emissive: true); // Hyper-bright Eyes
            var matMouth = GetMat("Dragon_Mouth", new Color(1.0f, 0.3f, 0.05f), emissive: true); // Intense Throat Glow

            // Body (Chest & Torso)
            CreateBox("Torso", root.transform, new Vector3(0f, 1.8f, 0f), new Vector3(2.2f, 2.0f, 3.5f), matBody);
            CreateBox("Chest", root.transform, new Vector3(0f, 1.9f, 1.0f), new Vector3(2.0f, 2.2f, 2.0f), matBody);
            CreateBox("Belly", root.transform, new Vector3(0f, 1.3f, 0.3f), new Vector3(1.6f, 1.2f, 2.8f), matUnder);
            // Segmented belly plates
            for (int i = 0; i < 5; i++)
            {
                float pz = 1.5f - (i * 0.55f);
                float w = 1.3f - Mathf.Abs(pz) * 0.08f;
                CreateBox($"BellyPlate_{i}", root.transform, new Vector3(0f, 0.72f, pz), new Vector3(w, 0.12f, 0.42f), matUnder);
            }

            // Neck & Head
            var neck1 = CreateBox("Neck_1", root.transform, new Vector3(0f, 2.5f, 1.8f), new Vector3(1.2f, 1.2f, 1.5f), matBody, Quaternion.Euler(25f, 0f, 0f));
            var neck2 = CreateBox("Neck_2", root.transform, new Vector3(0f, 3.2f, 2.4f), new Vector3(1.0f, 1.2f, 1.4f), matBody, Quaternion.Euler(15f, 0f, 0f));
            // Neck throat plates + side spikes
            CreateBox("NeckPlate_1", neck1.transform, new Vector3(0f, -0.7f, 0.2f), new Vector3(0.9f, 0.15f, 1.0f), matUnder);
            CreateBox("NeckPlate_2", neck2.transform, new Vector3(0f, -0.7f, 0.2f), new Vector3(0.75f, 0.15f, 0.95f), matUnder);
            CreateBox("NeckSpike_L", neck2.transform, new Vector3(0.55f, 0.2f, -0.2f), new Vector3(0.18f, 0.4f, 0.3f), matGold, Quaternion.Euler(0f, 0f, 30f));
            CreateBox("NeckSpike_R", neck2.transform, new Vector3(-0.55f, 0.2f, -0.2f), new Vector3(0.18f, 0.4f, 0.3f), matGold, Quaternion.Euler(0f, 0f, -30f));
            var head = CreateBox("Head", root.transform, new Vector3(0f, 3.8f, 3.0f), new Vector3(1.4f, 1.3f, 2.0f), matBody);
            var snout = CreateBox("Snout", head.transform, new Vector3(0f, -0.1f, 1.2f), new Vector3(1.0f, 0.9f, 1.2f), matBody);
            var jaw = CreateBox("LowerJaw", head.transform, new Vector3(0f, -0.6f, 0.8f), new Vector3(0.9f, 0.4f, 1.3f), matDark);

            // Horns & Eyes
            CreateBox("Horn_L", head.transform, new Vector3(0.6f, 0.8f, -0.4f), new Vector3(0.3f, 1.4f, 0.4f), matGold, Quaternion.Euler(-35f, 15f, 25f));
            CreateBox("Horn_R", head.transform, new Vector3(-0.6f, 0.8f, -0.4f), new Vector3(0.3f, 1.4f, 0.4f), matGold, Quaternion.Euler(-35f, -15f, -25f));
            // Brow ridge
            CreateBox("Brow_L", head.transform, new Vector3(0.5f, 0.45f, 0.7f), new Vector3(0.5f, 0.2f, 0.4f), matDark, Quaternion.Euler(20f, 0f, -15f));
            CreateBox("Brow_R", head.transform, new Vector3(-0.5f, 0.45f, 0.7f), new Vector3(0.5f, 0.2f, 0.4f), matDark, Quaternion.Euler(20f, 0f, 15f));
            // Nose horn
            CreateBox("NoseHorn", head.transform, new Vector3(0f, 0.5f, 1.6f), new Vector3(0.25f, 0.7f, 0.5f), matGold, Quaternion.Euler(-25f, 0f, 0f));
            // Head crest spikes
            CreateBox("Crest_L", head.transform, new Vector3(0.45f, 0.75f, 0.4f), new Vector3(0.2f, 0.5f, 0.3f), matGold, Quaternion.Euler(-15f, 0f, -25f));
            CreateBox("Crest_R", head.transform, new Vector3(-0.45f, 0.75f, 0.4f), new Vector3(0.2f, 0.5f, 0.3f), matGold, Quaternion.Euler(-15f, 0f, 25f));
            // Chin spike
            CreateBox("ChinSpike", head.transform, new Vector3(0f, -0.85f, 0.6f), new Vector3(0.2f, 0.45f, 0.3f), matGold, Quaternion.Euler(20f, 0f, 0f));
            // Tongue + fire throat glow
            CreateBox("Tongue", jaw.transform, new Vector3(0f, -0.08f, 0.3f), new Vector3(0.5f, 0.12f, 0.9f), matMouth);
            CreateBox("ThroatGlow", head.transform, new Vector3(0f, -0.4f, -0.2f), new Vector3(0.6f, 0.3f, 0.6f), matMouth);
            CreateBox("Eye_L", head.transform, new Vector3(0.72f, 0.2f, 0.5f), new Vector3(0.25f, 0.25f, 0.25f), matEye);
            CreateBox("Eye_R", head.transform, new Vector3(-0.72f, 0.2f, 0.5f), new Vector3(0.25f, 0.25f, 0.25f), matEye);
            // Nostrils
            CreateBox("Nostril_L", snout.transform, new Vector3(0.28f, 0.32f, 0.55f), new Vector3(0.18f, 0.12f, 0.2f), matDark);
            CreateBox("Nostril_R", snout.transform, new Vector3(-0.28f, 0.32f, 0.55f), new Vector3(0.18f, 0.12f, 0.2f), matDark);
            // Teeth rows (upper + lower fangs)
            for (int i = 0; i < 4; i++)
            {
                float tz = 0.55f + i * 0.35f;
                float tx = 0.42f - (i % 2) * 0.06f;
                CreateBox($"ToothU_L{i}", head.transform, new Vector3(tx, -0.45f, tz), new Vector3(0.14f, 0.3f, 0.18f), matGold, Quaternion.Euler(0f, 0f, 8f));
                CreateBox($"ToothU_R{i}", head.transform, new Vector3(-tx, -0.45f, tz), new Vector3(0.14f, 0.3f, 0.18f), matGold, Quaternion.Euler(0f, 0f, -8f));
                CreateBox($"ToothL_L{i}", jaw.transform, new Vector3(tx * 0.8f, -0.12f, tz * 0.8f + 0.1f), new Vector3(0.12f, 0.24f, 0.16f), matGold, Quaternion.Euler(0f, 0f, -8f));
                CreateBox($"ToothL_R{i}", jaw.transform, new Vector3(-tx * 0.8f, -0.12f, tz * 0.8f + 0.1f), new Vector3(0.12f, 0.24f, 0.16f), matGold, Quaternion.Euler(0f, 0f, 8f));
            }

            // Spine Ridge Plates
            for (int i = 0; i < 7; i++)
            {
                float z = 1.6f - (i * 0.6f);
                float y = 2.9f + (i * 0.1f);
                CreateBox($"SpinePlate_{i}", root.transform, new Vector3(0f, y, z), new Vector3(0.3f, 0.6f, 0.5f), matGold, Quaternion.Euler(45f, 0f, 0f));
            }

            // Tail Segments (flat under root so scale doesn't compound)
            Transform tailTip = root.transform;
            for (int i = 1; i <= 6; i++)
            {
                float tz = -1.6f - (i * 1.1f);
                float ty = 1.8f - (i * 0.15f);
                float scale = Mathf.Max(0.4f, 1.5f - (i * 0.2f));
                var tailSeg = CreateBox($"Tail_{i}", root.transform, new Vector3(0f, ty, tz), new Vector3(scale, scale, 1.2f), matBody);
                CreateBox($"TailSpike_{i}", tailSeg.transform, new Vector3(0f, scale * 0.6f, 0f), new Vector3(0.2f, 0.4f, 0.3f), matGold, Quaternion.Euler(30f, 0f, 0f));
                tailTip = tailSeg.transform;
            }
            // Tail Blade (twin)
            CreateBox("TailBlade", tailTip, new Vector3(0f, 0.2f, -1.0f), new Vector3(0.2f, 0.8f, 1.2f), matGold, Quaternion.Euler(-30f, 0f, 0f));
            CreateBox("TailBlade_L", tailTip, new Vector3(0.35f, 0.1f, -0.7f), new Vector3(0.15f, 0.55f, 0.9f), matGold, Quaternion.Euler(-30f, 15f, 0f));
            CreateBox("TailBlade_R", tailTip, new Vector3(-0.35f, 0.1f, -0.7f), new Vector3(0.15f, 0.55f, 0.9f), matGold, Quaternion.Euler(-30f, -15f, 0f));

            // Shoulder spikes
            for (int i = 0; i < 2; i++)
            {
                float sx = 0.9f + i * 0.15f;
                float sz = 1.1f - i * 0.7f;
                CreateBox($"ShoulderSpike_L{i}", root.transform, new Vector3(sx, 2.7f, sz), new Vector3(0.2f, 0.5f, 0.3f), matGold, Quaternion.Euler(0f, 0f, -35f));
                CreateBox($"ShoulderSpike_R{i}", root.transform, new Vector3(-sx, 2.7f, sz), new Vector3(0.2f, 0.5f, 0.3f), matGold, Quaternion.Euler(0f, 0f, 35f));
            }

            // Haunches (hip muscles) + hip spikes
            for (int i = 0; i < 2; i++)
            {
                float hx = i == 0 ? 1.0f : -1.0f;
                CreateBox($"Haunch_{ (i == 0 ? 'L' : 'R') }", root.transform, new Vector3(hx, 1.6f, -1.1f), new Vector3(0.8f, 1.4f, 1.5f), matBody);
                CreateBox($"HipSpike_{ (i == 0 ? 'L' : 'R') }", root.transform, new Vector3(hx * 1.25f, 2.3f, -1.0f), new Vector3(0.2f, 0.55f, 0.3f), matGold, Quaternion.Euler(0f, 0f, -hx * 40f));
            }

            // Pecs
            CreateBox("Pec_L", root.transform, new Vector3(0.55f, 2.1f, 1.7f), new Vector3(0.9f, 1.0f, 0.6f), matBody, Quaternion.Euler(10f, 0f, -10f));
            CreateBox("Pec_R", root.transform, new Vector3(-0.55f, 2.1f, 1.7f), new Vector3(0.9f, 1.0f, 0.6f), matBody, Quaternion.Euler(10f, 0f, 10f));

            // Wings (Left & Right)
            BuildWing(root.transform, "Wing_L", 1f, matBody, matWing, matGold);
            BuildWing(root.transform, "Wing_R", -1f, matBody, matWing, matGold);

            // Legs & Claws (Front & Back)
            BuildLeg(root.transform, "Leg_FL", 1.1f, 1.2f, 1.2f, matBody, matGold);
            BuildLeg(root.transform, "Leg_FR", -1.1f, 1.2f, 1.2f, matBody, matGold);
            BuildLeg(root.transform, "Leg_BL", 1.3f, 1.2f, -1.0f, matBody, matGold);
            BuildLeg(root.transform, "Leg_BR", -1.3f, 1.2f, -1.0f, matBody, matGold);

            return root;
        }

        static void BuildWing(Transform root, string name, float xSign, Material matBone, Material matMembrane, Material matGold)
        {
            var wingRoot = new GameObject(name);
            wingRoot.transform.SetParent(root, false);
            wingRoot.transform.localPosition = new Vector3(xSign * 1.1f, 2.5f, 0.2f);

            // Shoulder / Struts
            CreateBox("Strut1", wingRoot.transform, new Vector3(xSign * 1.5f, 0.5f, -0.2f), new Vector3(3.0f, 0.35f, 0.35f), matBone, Quaternion.Euler(0f, xSign * 30f, xSign * 25f));
            CreateBox("Strut2", wingRoot.transform, new Vector3(xSign * 2.8f, 1.2f, -0.6f), new Vector3(2.5f, 0.25f, 0.25f), matBone, Quaternion.Euler(15f, xSign * 20f, xSign * 45f));
            CreateBox("Strut3", wingRoot.transform, new Vector3(xSign * 2.0f, -0.2f, -0.5f), new Vector3(2.8f, 0.25f, 0.25f), matBone, Quaternion.Euler(-15f, xSign * 35f, xSign * 10f));

            // Membrane panels (Low poly web, fuller wing coverage)
            CreateBox("Membrane_1", wingRoot.transform, new Vector3(xSign * 1.8f, 0.3f, -0.3f), new Vector3(2.6f, 0.08f, 1.8f), matMembrane, Quaternion.Euler(10f, xSign * 25f, xSign * 30f));
            CreateBox("Membrane_2", wingRoot.transform, new Vector3(xSign * 2.5f, 0.8f, -0.5f), new Vector3(2.2f, 0.08f, 1.5f), matMembrane, Quaternion.Euler(20f, xSign * 20f, xSign * 40f));
            CreateBox("Membrane_3", wingRoot.transform, new Vector3(xSign * 1.2f, 0.0f, 0.4f), new Vector3(2.2f, 0.08f, 1.6f), matMembrane, Quaternion.Euler(-5f, xSign * 30f, xSign * 20f));
            CreateBox("Membrane_4", wingRoot.transform, new Vector3(xSign * 0.9f, -0.4f, 0.6f), new Vector3(2.0f, 0.08f, 1.4f), matMembrane, Quaternion.Euler(-15f, xSign * 35f, xSign * 15f));
            CreateBox("Membrane_5", wingRoot.transform, new Vector3(xSign * 3.0f, 0.0f, -0.8f), new Vector3(1.8f, 0.08f, 1.2f), matMembrane, Quaternion.Euler(25f, xSign * 15f, xSign * 50f));
            // Wing claw (thumb spike at wrist)
            CreateBox("WingClaw", wingRoot.transform, new Vector3(xSign * 2.9f, 1.6f, -0.2f), new Vector3(0.18f, 0.55f, 0.25f), matGold, Quaternion.Euler(30f, 0f, xSign * 25f));
        }

        static void BuildLeg(Transform root, string name, float xSign, float y, float z, Material matBody, Material matGold)
        {
            var leg = CreateBox(name, root, new Vector3(xSign, y + 0.24f, z), new Vector3(0.7f, 1.2f, 0.8f), matBody, Quaternion.Euler(15f, 0f, 0f));
            CreateBox("Foot", leg.transform, new Vector3(0f, -1.0f, 0.3f), new Vector3(0.6f, 0.4f, 0.9f), matBody);
            CreateBox("Claw1", leg.transform, new Vector3(0.2f, -1.0f, 0.7f), new Vector3(0.15f, 0.3f, 0.25f), matGold);
            CreateBox("Claw2", leg.transform, new Vector3(-0.2f, -1.0f, 0.7f), new Vector3(0.15f, 0.3f, 0.25f), matGold);
            CreateBox("Claw3", leg.transform, new Vector3(0f, -1.02f, 0.78f), new Vector3(0.15f, 0.32f, 0.28f), matGold);
            // Knee + heel spikes
            CreateBox("KneeSpike", leg.transform, new Vector3(0f, 0.5f, 0.35f), new Vector3(0.16f, 0.4f, 0.25f), matGold, Quaternion.Euler(-25f, 0f, 0f));
            CreateBox("HeelSpike", leg.transform, new Vector3(0f, -0.55f, -0.45f), new Vector3(0.16f, 0.35f, 0.25f), matGold, Quaternion.Euler(20f, 0f, 0f));
        }

        static GameObject CreateBox(string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat, Quaternion? localRot = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);

            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            if (localRot.HasValue) go.transform.localRotation = localRot.Value;

            var rend = go.GetComponent<Renderer>();
            if (rend != null) rend.sharedMaterial = mat;

            return go;
        }

        static Material GetMat(string name, Color color, bool emissive = false, float metallic = 0f, float smoothness = 0f)
        {
            Directory.CreateDirectory(MatDir);
            string path = $"{MatDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                AssetDatabase.CreateAsset(mat, path);
            }
            // Always apply properties so edits to this builder take effect on existing assets too,
            // not just on freshly created ones.
            mat.color = color;
            if (emissive)
            {
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", color * 2f);
            }
            else
            {
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", Color.black);
            }
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            return mat;
        }
    }
}
