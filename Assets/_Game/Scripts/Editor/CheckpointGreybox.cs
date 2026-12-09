using System;
using UnityEditor;
using UnityEngine;

internal sealed class CheckpointGreybox
{
    private const string MaterialFolder = "Assets/_Game/Materials/Greybox Materials";

    private readonly float floor;
    private readonly Material concrete;
    private readonly Material road;
    private readonly Material fabric;
    private readonly Material accent;
    private readonly Material metal;
    private readonly Material wood;
    private readonly Material screen;

    internal CheckpointGreybox(float floor, Shader shader)
    {
        this.floor = floor;
        if (!AssetDatabase.IsValidFolder(MaterialFolder))
            AssetDatabase.CreateFolder("Assets/_Game/Materials", "Greybox Materials");

        concrete = GetMaterial(shader, "Concrete", new Color32(139, 143, 133, 255));
        road = GetMaterial(shader, "Road", new Color32(79, 83, 83, 255));
        fabric = GetMaterial(shader, "Tent Canvas", new Color32(149, 154, 111, 255));
        accent = GetMaterial(shader, "Checkpoint Orange", new Color32(210, 135, 62, 255));
        metal = GetMaterial(shader, "Dark Metal", new Color32(69, 84, 89, 255));
        wood = GetMaterial(shader, "Crate Wood", new Color32(140, 108, 76, 255));
        screen = GetMaterial(shader, "Terminal Screen", new Color32(46, 112, 121, 255));
    }

    internal void Build(Transform environment)
    {
        BuildCamp(CheckpointGreyboxSetup.NewObject("RefugeeCamp", environment).transform);
        BuildCheckpoint(CheckpointGreyboxSetup.NewObject("Checkpoint", environment).transform);
        BuildStreet(CheckpointGreyboxSetup.NewObject("AbandonedStreet", environment).transform);
    }

    private void BuildCamp(Transform camp)
    {
        Block(camp, "Camp Ground Marking", 0, 0.006f, -18.5f, 39.5f, 0.012f, 22.5f, fabric, false);
        Block(camp, "West Camp Boundary", -20, 1, -18.5f, 0.4f, 2, 23, concrete);
        Block(camp, "East Camp Boundary", 20, 1, -18.5f, 0.4f, 2, 23, concrete);
        Block(camp, "Rear Camp Boundary", 0, 1, -30, 40, 2, 0.4f, concrete);

        Transform office = CheckpointGreyboxSetup.NewObject("Guard Office", camp).transform;
        Block(office, "Left Wall", -15, 1.4f, -13.5f, 0.3f, 2.8f, 7, concrete);
        Block(office, "Right Wall", -9, 1.4f, -13.5f, 0.3f, 2.8f, 7, concrete);
        Block(office, "Back Wall", -12, 1.4f, -17, 6, 2.8f, 0.3f, concrete);
        Block(office, "Front Left Wall", -14.05f, 1.4f, -10, 1.9f, 2.8f, 0.3f, concrete);
        Block(office, "Front Right Wall", -9.95f, 1.4f, -10, 1.9f, 2.8f, 0.3f, concrete);
        Block(office, "Roof", -12, 2.87f, -13.5f, 6.4f, 0.14f, 7.4f, metal);
        Block(office, "Entrance Header", -12, 2.55f, -10, 2.2f, 0.5f, 0.34f, accent);
        Table(office, "Desk", -12, -14.4f, wood);

        Transform terminal = CheckpointGreyboxSetup.NewObject("Computer Terminal", office).transform;
        Block(terminal, "Stand", -12, 0.94f, -14.5f, 0.34f, 0.18f, 0.28f, metal, false);
        Renderer monitor = Block(terminal, "Monitor", -12, 1.31f, -14.5f, 0.95f, 0.58f, 0.32f, screen);
        CheckpointGreyboxSetup.AddTest(terminal.gameObject, monitor, "[E] Use Terminal");

        Tent(camp, "Refugee Tent A", 7, -16);
        Tent(camp, "Refugee Tent B", 14, -16);
        Tent(camp, "Refugee Tent C", 10, -24);
        Transform storage = CheckpointGreyboxSetup.NewObject("Storage", camp).transform;
        Block(storage, "Crate A", -5, 0.55f, -21, 1.25f, 1.1f, 1.25f, wood);
        Block(storage, "Crate B", -3.4f, 0.45f, -22, 1.2f, 0.9f, 1.2f, wood);
        Block(storage, "Crate C", -6.4f, 0.45f, -22.5f, 1.2f, 0.9f, 1.2f, wood);
    }

    private void BuildCheckpoint(Transform checkpoint)
    {
        Block(checkpoint, "West Checkpoint Boundary", -20, 1, 0.5f, 0.4f, 2, 15, concrete);
        Block(checkpoint, "East Checkpoint Boundary", 20, 1, 0.5f, 0.4f, 2, 15, concrete);

        Transform inspection = CheckpointGreyboxSetup.NewObject("Inspection Platform", checkpoint).transform;
        Block(inspection, "Raised Deck", -5.75f, 0.09f, 0.5f, 5.5f, 0.18f, 5, concrete);
        Block(inspection, "Deck Edge Marking", -5.75f, 0.187f, 2.8f, 5.1f, 0.012f, 0.16f, accent, false);
        Point(checkpoint, "InspectionPoint", -5.75f, 0.18f, 0.5f).rotation = Quaternion.Euler(0, 90, 0);
        Table(checkpoint, "Equipment Table", -10.5f, 0.5f, metal);

        Transform waiting = CheckpointGreyboxSetup.NewObject("Survivor Waiting Area", checkpoint).transform;
        Block(waiting, "Waiting Area Marking", 7.5f, 0.006f, 3, 5.5f, 0.012f, 6, concrete, false);
        Block(waiting, "Waiting Rail West", 4.8f, 0.45f, 3.75f, 0.22f, 0.9f, 4.5f, metal);
        Block(waiting, "Waiting Rail East", 10.2f, 0.45f, 3.75f, 0.22f, 0.9f, 4.5f, metal);
        Point(checkpoint, "SurvivorSpawnPoint", 7.5f, 0, 4.5f).rotation = Quaternion.Euler(0, 180, 0);

        Transform gate = CheckpointGreyboxSetup.NewObject("Security Gate", checkpoint).transform;
        Block(gate, "West Security Barrier", -11.35f, 0.75f, 8, 17.3f, 1.5f, 0.55f, concrete);
        Block(gate, "East Security Barrier", 11.35f, 0.75f, 8, 17.3f, 1.5f, 0.55f, concrete);
        Block(gate, "West Gate Post", -2.95f, 1.35f, 8, 0.5f, 2.7f, 0.65f, accent);
        Block(gate, "East Gate Post", 2.95f, 1.35f, 8, 0.5f, 2.7f, 0.65f, accent);
        Block(gate, "Gate Threshold Marking", 0, 0.006f, 8, 5.4f, 0.012f, 0.55f, accent, false);
    }

    private void BuildStreet(Transform street)
    {
        Block(street, "Street Surface Marking", 0, 0.006f, 19, 13, 0.012f, 21.5f, road, false);
        for (int z = 11; z <= 27; z += 4)
            Block(street, $"Lane Marking {z}", 0, 0.016f, z, 0.14f, 0.012f, 2, concrete, false);

        Block(street, "West Street Boundary", -20, 1, 19, 0.4f, 2, 22, concrete);
        Block(street, "East Street Boundary", 20, 1, 19, 0.4f, 2, 22, concrete);
        Block(street, "Street End Boundary", 0, 1, 30, 40, 2, 0.4f, concrete);

        Building(street, "Building A", -13, 15.5f, 7, 5.5f, 7);
        Building(street, "Building B", -12.5f, 24.5f, 8, 4.5f, 6);
        Building(street, "Building C", 13, 20.5f, 8, 6, 8);
        Block(street, "Street Barricade West", -4.8f, 0.52f, 13, 2.8f, 1.04f, 0.55f, accent);
        Block(street, "Street Barricade East", 4.7f, 0.52f, 23, 3, 1.04f, 0.55f, accent);

        Transform supply = CheckpointGreyboxSetup.NewObject("Supply Crate", street).transform;
        Renderer crate = Block(supply, "Crate Body", 6, 0.62f, 16, 1.5f, 1.24f, 1.3f, wood);
        Block(supply, "Crate Lid", 6, 1.285f, 16, 1.58f, 0.09f, 1.38f, metal, false);
        CheckpointGreyboxSetup.AddTest(supply.gameObject, crate, "[E] Inspect Supply Crate");
        Point(street, "ZombieSpawnPoint", 0, 0, 26).rotation = Quaternion.Euler(0, 180, 0);
    }

    private void Tent(Transform camp, string name, float x, float z)
    {
        Transform tent = Point(camp, name, x, 0, z);
        Block(tent, "Canvas Left", x - 1.125f, 1.22f, z, 3.22f, 0.13f, 4, fabric, true, 44);
        Block(tent, "Canvas Right", x + 1.125f, 1.22f, z, 3.22f, 0.13f, 4, fabric, true, -44);
        Block(tent, "Canvas Back", x, 0.48f, z - 1.98f, 3.5f, 0.96f, 0.13f, fabric);
    }

    private void Table(Transform zone, string name, float x, float z, Material top)
    {
        Transform table = Point(zone, name, x, 0, z);
        Block(table, "Top", x, 0.76f, z, 2.4f, 0.16f, 0.95f, top);
        Block(table, "Left Support", x - 0.96f, 0.34f, z, 0.16f, 0.68f, 0.76f, metal);
        Block(table, "Right Support", x + 0.96f, 0.34f, z, 0.16f, 0.68f, 0.76f, metal);
    }

    private void Building(Transform street, string name, float x, float z, float width, float height, float depth)
    {
        Transform building = Point(street, name, x, 0, z);
        Block(building, "Building Mass", x, height * 0.5f, z, width, height, depth, concrete);
        Block(building, "Roof Edge", x, height + 0.08f, z, width + 0.25f, 0.16f, depth + 0.25f, metal, false);
    }

    private Transform Point(Transform parent, string name, float x, float y, float z)
    {
        Transform point = CheckpointGreyboxSetup.NewObject(name, parent).transform;
        point.position = new Vector3(x, floor + y, z);
        return point;
    }

    private Renderer Block(Transform parent, string name, float x, float y, float z,
        float width, float height, float depth, Material material, bool solid = true, float tilt = 0)
    {
        GameObject item = GameObject.CreatePrimitive(PrimitiveType.Cube);
        item.name = name;
        item.transform.SetParent(parent, false);
        item.transform.SetPositionAndRotation(new Vector3(x, floor + y, z), Quaternion.Euler(0, 0, tilt));
        item.transform.localScale = new Vector3(width, height, depth);
        if (!solid)
            UnityEngine.Object.DestroyImmediate(item.GetComponent<Collider>());

        Renderer renderer = item.GetComponent<Renderer>();
        renderer.sharedMaterial = material;
        Undo.RegisterCreatedObjectUndo(item, "Build checkpoint greybox");
        return renderer;
    }

    private static Material GetMaterial(Shader shader, string name, Color color)
    {
        string path = $"{MaterialFolder}/{name}.mat";
        UnityEngine.Object existing = AssetDatabase.LoadMainAssetAtPath(path);
        if (existing is Material material)
            return material;
        if (existing != null)
            throw new InvalidOperationException($"An unrelated asset occupies {path}.");

        Material result = new Material(shader);
        result.SetColor("_BaseColor", color);
        AssetDatabase.CreateAsset(result, path);
        return result;
    }
}
