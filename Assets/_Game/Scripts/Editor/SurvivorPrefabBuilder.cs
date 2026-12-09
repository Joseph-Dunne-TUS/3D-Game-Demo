using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

internal static class SurvivorPrefabBuilder
{
    private const string ModelPath = "Assets/Models/SyntyStudios/PolygonStarter/Prefabs/Characters/SM_Character_Male_01.prefab";
    private const string PrefabPath = "Assets/_Game/Prefabs/Characters/Survivor.prefab";
    private const string MaterialFolder = "Assets/_Game/Materials/Survivor Symptoms";

    internal static SurvivorNPC GetOrCreate()
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (existing != null)
            return existing.GetComponent<SurvivorNPC>() ?? throw new InvalidOperationException("Survivor.prefab has no SurvivorNPC.");

        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (model == null || shader == null)
            throw new InvalidOperationException("The imported Synty survivor model or the URP Lit shader is missing.");

        SurvivorSetup.EnsureFolder("Assets/_Game/Prefabs", "Characters");
        SurvivorSetup.EnsureFolder("Assets/_Game/Materials", "Survivor Symptoms");
        Material[] materials =
        {
            GetMaterial(shader, "Bite Mark", new Color32(132, 32, 40, 255)),
            GetMaterial(shader, "Scratch", new Color32(211, 57, 57, 255)),
            GetMaterial(shader, "Bruising", new Color32(94, 51, 144, 255)),
            GetMaterial(shader, "Bloodshot Eyes", new Color32(214, 37, 46, 255)),
            GetMaterial(shader, "Skin Discoloration", new Color32(106, 146, 72, 255))
        };

        Scene preview = EditorSceneManager.NewPreviewScene();
        try
        {
            GameObject root = new GameObject("Survivor");
            SceneManager.MoveGameObjectToScene(root, preview);
            SurvivorNPC survivor = root.AddComponent<SurvivorNPC>();
            Transform visuals = Child(root.transform, "Visuals");
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(model, visuals);
            if (instance.TryGetComponent(out Animator animator))
                animator.enabled = false;

            // The imported rig faces +Z. Lower the arms from the bind pose for access from the front.
            Transform[] bones = instance.GetComponentsInChildren<Transform>(true);
            LowerArm(bones, "L", -1);
            LowerArm(bones, "R", 1);

            Transform points = Child(root.transform, "Examination Points");
            ExaminationPoint[] examinationPoints =
            {
                AddPoint(points, survivor, BodyRegion.Head, new Vector3(0, 1.684f, 0.02f), new Vector3(0.255f, 0.25f, 0.30f), Quaternion.identity, materials),
                AddPoint(points, survivor, BodyRegion.Neck, new Vector3(0, 1.488f, -0.02f), new Vector3(0.16f, 0.13f, 0.185f), Quaternion.identity, materials),
                AddArm(points, survivor, bones, BodyRegion.LeftArm, "L", materials),
                AddArm(points, survivor, bones, BodyRegion.RightArm, "R", materials),
                AddPoint(points, survivor, BodyRegion.Torso, new Vector3(0, 1.132f, 0), new Vector3(0.32f, 0.52f, 0.26f), Quaternion.identity, materials)
            };

            Transform legs = Child(root.transform, "Lower Body Collision");
            legs.localPosition = new Vector3(0, 0.46f, 0);
            legs.gameObject.AddComponent<BoxCollider>().size = new Vector3(0.35f, 0.92f, 0.27f);

            SerializedObject wiring = new SerializedObject(survivor);
            SerializedProperty pointRefs = wiring.FindProperty("examinationPoints");
            pointRefs.arraySize = examinationPoints.Length;
            for (int i = 0; i < examinationPoints.Length; i++)
                pointRefs.GetArrayElementAtIndex(i).objectReferenceValue = examinationPoints[i];

            wiring.FindProperty("processingTarget").objectReferenceValue = examinationPoints[(int)BodyRegion.Torso].transform;
            wiring.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            if (prefab == null)
                throw new InvalidOperationException("Unity could not save Survivor.prefab.");

            return prefab.GetComponent<SurvivorNPC>();
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(preview);
        }
    }

    private static void LowerArm(Transform[] bones, string side, float sign)
    {
        Transform shoulder = FindBone(bones, "Shoulder_" + side);
        Transform elbow = FindBone(bones, "Elbow_" + side);
        Vector3 lowered = new Vector3(sign * 0.32f, -0.95f, 0.03f);
        shoulder.rotation = Quaternion.FromToRotation(elbow.position - shoulder.position, lowered) * shoulder.rotation;
        PrefabUtility.RecordPrefabInstancePropertyModifications(shoulder);
    }

    private static ExaminationPoint AddArm(Transform points, SurvivorNPC survivor, Transform[] bones, BodyRegion region,
        string side, Material[] materials)
    {
        Transform shoulder = FindBone(bones, "Shoulder_" + side);
        Transform elbow = FindBone(bones, "Elbow_" + side);
        Vector3 center = Vector3.Lerp(shoulder.position, elbow.position, 0.7f);
        Quaternion orientation = Quaternion.FromToRotation(Vector3.up, shoulder.position - elbow.position);
        return AddPoint(points, survivor, region, center, new Vector3(0.16f, 0.33f, 0.19f), orientation, materials);
    }

    private static Transform FindBone(Transform[] bones, string name) => bones.First(bone => bone.name == name);

    private static ExaminationPoint AddPoint(Transform parent, SurvivorNPC survivor, BodyRegion region,
        Vector3 center, Vector3 size, Quaternion orientation, Material[] materials)
    {
        Transform point = Child(parent, SurvivorNPC.RegionLabel(region));
        point.SetPositionAndRotation(center, orientation);
        ExaminationPoint component = point.gameObject.AddComponent<ExaminationPoint>();
        point.GetComponent<BoxCollider>().size = size;
        SerializedObject wiring = new SerializedObject(component);
        wiring.FindProperty("region").enumValueIndex = (int)region;
        wiring.FindProperty("survivor").objectReferenceValue = survivor;
        SerializedProperty indicators = wiring.FindProperty("indicators");
        indicators.arraySize = materials.Length;
        float front = size.z * 0.5f;
        for (int i = 0; i < materials.Length; i++)
        {
            SymptomType symptom = (SymptomType)(i + 1);
            Transform indicator = Child(point, materials[i].name);
            float x = size.x * (i - 2) * 0.12f;
            if (region == BodyRegion.Head && symptom == SymptomType.BloodshotEyes)
            {
                Mark(indicator, "Left Eye Mark", materials[i], PrimitiveType.Sphere, new Vector3(-0.057f, -0.017f, 0.111f), new Vector3(0.025f, 0.013f, 0.016f));
                Mark(indicator, "Right Eye Mark", materials[i], PrimitiveType.Sphere, new Vector3(0.057f, -0.017f, 0.111f), new Vector3(0.025f, 0.013f, 0.016f));
            }
            else
            {
                Mark(indicator, "Mark", materials[i], symptom == SymptomType.Scratch ? PrimitiveType.Cube : PrimitiveType.Sphere,
                    new Vector3(x, i % 2 == 0 ? 0.012f : -0.016f, front),
                    symptom == SymptomType.Scratch ? new Vector3(0.013f, 0.07f, 0.013f) : new Vector3(0.051f, 0.038f, 0.022f));
            }

            indicator.gameObject.SetActive(false);
            SerializedProperty entry = indicators.GetArrayElementAtIndex(i);
            entry.FindPropertyRelative("symptom").enumValueIndex = (int)symptom;
            entry.FindPropertyRelative("visual").objectReferenceValue = indicator.gameObject;
        }

        wiring.ApplyModifiedPropertiesWithoutUndo();
        return component;
    }

    private static void Mark(Transform parent, string name, Material material, PrimitiveType shape, Vector3 position, Vector3 scale)
    {
        GameObject mark = GameObject.CreatePrimitive(shape);
        mark.name = name;
        mark.transform.SetParent(parent, false);
        mark.transform.localPosition = position;
        mark.transform.localScale = scale;
        UnityEngine.Object.DestroyImmediate(mark.GetComponent<Collider>());
        mark.GetComponent<Renderer>().sharedMaterial = material;
    }

    private static Material GetMaterial(Shader shader, string name, Color color)
    {
        string path = $"{MaterialFolder}/{name}.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null)
            return material;

        if (AssetDatabase.LoadMainAssetAtPath(path) != null)
            throw new InvalidOperationException($"An unrelated asset occupies {path}.");

        material = new Material(shader);
        material.SetColor("_BaseColor", color);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static Transform Child(Transform parent, string name)
    {
        GameObject child = new GameObject(name);
        child.transform.SetParent(parent, false);
        return child.transform;
    }
}
