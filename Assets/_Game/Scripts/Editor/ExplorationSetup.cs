using System;
using System.Linq;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

internal static class ExplorationSetup
{
    private const string ScenePath = "Assets/_Game/Scenes/BorderIsolation.unity";
    private const string InputPath = "Assets/InputSystem_Actions.inputactions";
    private const string ZombiePath = "Assets/_Game/Prefabs/Characters/Zombie.prefab";
    private const string NavPath = "Assets/_Game/Scenes/Street Navigation.asset";
    private const string MaterialFolder = "Assets/_Game/Materials/Exploration";
    private const string CrateModelPath = "Assets/Models/SyntyStudios/PolygonAdventure/Prefabs/Props/SM_Prop_Crate_01.prefab";
    private const string SetupName = "Set Up Exploration";

    [MenuItem("Tools/Border Isolation/Set Up Exploration")]
    private static void Run()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath || scene.isDirty)
        {
            Debug.LogWarning("Open the saved BorderIsolation scene in Edit Mode before setting up exploration.");
            return;
        }

        try { Configure(scene); }
        catch (Exception exception) { Debug.LogError($"Exploration setup stopped: {exception.Message}"); }
    }

    private static void Configure(Scene scene)
    {
        Transform player = Root(scene, "PLAYER").Find("Player");
        if (player != null && player.GetComponent<PlayerHealth>() != null)
        {
            Debug.Log("Exploration is already configured. Existing scene objects and assets were preserved.");
            return;
        }

        Transform environment = Root(scene, "ENVIRONMENT");
        Transform street = environment.Find("AbandonedStreet");
        Transform checkpoint = environment.Find("Checkpoint");
        Transform canvas = Root(scene, "UI").Find("GameplayCanvas");
        Transform systems = Root(scene, "SYSTEMS");
        Transform npcs = Root(scene, "NPCS");
        Transform originalCrate = street?.Find("Supply Crate");
        Transform spawn = street?.Find("ZombieSpawnPoint");
        Collider ground = environment.Find("Ground")?.GetComponent<Collider>();
        GameManager game = systems.GetComponentInChildren<GameManager>();
        CampManager camp = systems.GetComponentInChildren<CampManager>();
        PlayerInteraction interaction = player?.GetComponent<PlayerInteraction>();
        TMP_FontAsset font = TMP_Settings.defaultFontAsset;
        InputActionReference heal = AssetDatabase.LoadAllAssetsAtPath(InputPath).OfType<InputActionReference>()
            .FirstOrDefault(reference => reference.action?.name == "Heal" && reference.action.actionMap.name == "Exploration");
        if (checkpoint == null || canvas == null || originalCrate == null || spawn == null || ground == null ||
            game == null || camp == null || interaction == null || font == null || heal == null ||
            originalCrate.GetComponentInChildren<BoxCollider>() == null)
            throw new InvalidOperationException("The existing checkpoint, street, player, camp systems, Heal action and TMP font are required.");

        GameObject crateModel = AssetDatabase.LoadAssetAtPath<GameObject>(CrateModelPath);
        if (crateModel == null || crateModel.GetComponent<BoxCollider>() == null)
            throw new InvalidOperationException("The existing Polygon Adventure crate prefab and its BoxCollider are required.");

        if (environment.Find("Camp Safe Zone") != null || npcs.Find("Zombies") != null ||
            canvas.Find("Player Health HUD") != null || street.Find("Street Navigation") != null ||
            street.Find("Street Supplies") != null || street.Find("Zombie Patrol Points") != null ||
            checkpoint.Find("Exploration Notice") != null ||
            AssetDatabase.LoadMainAssetAtPath(NavPath) != null)
            throw new InvalidOperationException("An exploration object or bake already exists. The existing setup was preserved.");

        SurvivorSetup.EnsureFolder("Assets/_Game/Materials", "Exploration");
        Material infectedSkin = GetMaterial("Infected Skin", new Color32(117, 153, 99, 255));
        Material infectedClothes = GetMaterial("Infected Clothing", new Color32(95, 73, 110, 255));
        Material foodMarker = GetMaterial("Food Supply Marker", new Color32(113, 151, 73, 255));
        Material medicalMarker = GetMaterial("Medical Supply Marker", new Color32(194, 75, 65, 255));
        Material valuableMarker = GetMaterial("Valuable Supply Marker", new Color32(233, 174, 62, 255));
        GameObject zombiePrefab = GetZombiePrefab(infectedSkin, infectedClothes);

        float floor = ground.bounds.max.y;
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(SetupName);
        try
        {
            GameObject boundary = New("Camp Safe Zone", environment);
            boundary.transform.position = new Vector3(0f, floor + 1.4f, -11.2f);
            CampSafeZone safeZone = Undo.AddComponent<CampSafeZone>(boundary);

            PlayerHealth health = Undo.AddComponent<PlayerHealth>(player.gameObject);
            Bind(health, ("camp", camp), ("game", game), ("safeZone", safeZone), ("interaction", interaction), ("heal", heal));
            Bind(game, ("playerHealth", health));
            PlayerHealthUI hud = BuildHud(canvas, font, health);

            ConfigureFood(originalCrate, foodMarker, hud, camp, game);
            Transform supplies = New("Street Supplies", street).transform;
            CreateCrate(supplies, crateModel, "Medical Crate", new Vector3(-6.5f, floor, 17f), medicalMarker, 0, 0, 5, hud, camp, game);
            CreateCrate(supplies, crateModel, "Valuable Supplies", new Vector3(5.5f, floor, 27f), valuableMarker, 200, 0, 0, hud, camp, game);
            BuildNotice(checkpoint, font, floor);

            NavMeshSurface surface = BakeStreet(street, floor);
            Transform patrols = New("Zombie Patrol Points", street).transform;
            Transform westSpawn = Point("West Alley Spawn", patrols, new Vector3(-7.8f, floor, 23.5f));
            Transform roadPatrol = Point("Road Patrol", patrols, new Vector3(2.6f, floor, 22.8f));
            Transform westPatrol = Point("West Alley Patrol", patrols, new Vector3(-7.1f, floor, 19.3f));
            Transform zombies = New("Zombies", npcs).transform;
            Spawn("Street Zombie", zombiePrefab, zombies, spawn, roadPatrol, surface, health, interaction, safeZone);
            Spawn("Alley Zombie", zombiePrefab, zombies, westSpawn, westPatrol, surface, health, interaction, safeZone);

            AssetDatabase.CreateAsset(surface.navMeshData, NavPath);
            Undo.FlushUndoRecordObjects();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Unity could not save the configured scene.");

            Undo.CollapseUndoOperations(group);
            Debug.Log("Exploration configured. Street navigation is baked and both zombies have valid spawn and patrol routes.");
        }
        catch
        {
            Undo.RevertAllDownToGroup(group);
            throw;
        }
    }

    private static NavMeshSurface BakeStreet(Transform street, float floor)
    {
        NavMeshSurface surface = Undo.AddComponent<NavMeshSurface>(New("Street Navigation", street));
        // The south edge is beyond the z = 8 gate. The thin height range excludes building roofs.
        surface.collectObjects = CollectObjects.Volume;
        surface.center = new Vector3(0f, floor - 0.8f, 19.4f);
        surface.size = new Vector3(39.2f, 3.2f, 20.4f);
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.BuildNavMesh();
        if (surface.navMeshData == null ||
            !NavMesh.SamplePosition(new Vector3(0f, floor, 11f), out _, 0.6f, NavMesh.AllAreas) ||
            NavMesh.SamplePosition(new Vector3(0f, floor, 7.8f), out _, 0.45f, NavMesh.AllAreas))
            throw new InvalidOperationException("Street navigation has no walkable gate approach or extends into the camp.");

        return surface;
    }

    private static void Spawn(string name, GameObject prefab, Transform parent, Transform spawn, Transform patrol,
        NavMeshSurface surface, PlayerHealth player, PlayerInteraction interaction, CampSafeZone safeZone)
    {
        var filter = new NavMeshQueryFilter { agentTypeID = surface.agentTypeID, areaMask = NavMesh.AllAreas };
        var path = new NavMeshPath();
        if (!NavMesh.SamplePosition(spawn.position, out NavMeshHit start, .55f, filter) ||
            !NavMesh.SamplePosition(patrol.position, out NavMeshHit end, .55f, filter) ||
            !NavMesh.CalculatePath(start.position, end.position, filter, path) ||
            path.status != NavMeshPathStatus.PathComplete || safeZone.Contains(start.position))
            throw new InvalidOperationException($"{name} could not reach its patrol point from the configured spawn.");

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        Undo.RegisterCreatedObjectUndo(instance, SetupName);
        instance.name = name;
        Vector3 direction = end.position - start.position;
        direction.y = 0f;
        instance.transform.SetPositionAndRotation(start.position, Quaternion.LookRotation(direction));
        Bind(instance.GetComponent<ZombieAI>(), ("player", player), ("interaction", interaction), ("safeZone", safeZone), ("patrolPoint", patrol));
    }

    private static GameObject GetZombiePrefab(Material skin, Material clothing)
    {
        UnityEngine.Object existing = AssetDatabase.LoadMainAssetAtPath(ZombiePath);
        if (existing != null)
        {
            if (existing is GameObject prefab && prefab.GetComponent<ZombieAI>() != null &&
                prefab.GetComponent<NavMeshAgent>() != null && prefab.GetComponent<CapsuleCollider>() != null)
                return prefab;

            throw new InvalidOperationException("The existing Zombie prefab is missing its AI, agent or collider.");
        }

        Scene preview = EditorSceneManager.NewPreviewScene();
        try
        {
            GameObject root = new GameObject("Zombie");
            SceneManager.MoveGameObjectToScene(root, preview);
            NavMeshAgent agent = root.AddComponent<NavMeshAgent>();
            agent.radius = 0.36f;
            agent.height = 1.85f;
            agent.speed = 1.2f;
            agent.angularSpeed = 360f;
            agent.stoppingDistance = 0.18f;
            agent.autoTraverseOffMeshLink = false;
            CapsuleCollider solid = root.AddComponent<CapsuleCollider>();
            solid.radius = 0.34f;
            solid.height = 1.80f;
            solid.center = Vector3.up * 0.90f;
            root.AddComponent<ZombieAI>();

            Transform model = new GameObject("Visuals").transform;
            model.SetParent(root.transform, false);
            Block("Coat", model, new Vector3(0, 1.13f, 0), new Vector3(.46f, .52f, .27f), clothing, 9);
            Block("Head", model, new Vector3(.03f, 1.60f, .09f), new Vector3(.29f, .33f, .29f), skin, 12);
            Block("Left Arm", model, new Vector3(-.32f, 1.22f, .22f), new Vector3(.15f, .5f, .15f), skin, -58);
            Block("Right Arm", model, new Vector3(.33f, 1.06f, .18f), new Vector3(.15f, .51f, .15f), skin, -41);
            Block("Left Leg", model, new Vector3(-.13f, .45f, .05f), new Vector3(.19f, .86f, .22f), clothing, 4);
            Block("Right Leg", model, new Vector3(.13f, .45f, -.06f), new Vector3(.19f, .86f, .22f), clothing, -6);
            Block("Left Foot", model, new Vector3(-.13f, .085f, .10f), new Vector3(.20f, .16f, .34f), clothing);
            Block("Right Foot", model, new Vector3(.13f, .085f, .02f), new Vector3(.20f, .16f, .34f), clothing);
            return PrefabUtility.SaveAsPrefabAsset(root, ZombiePath) ?? throw new InvalidOperationException("Unity could not save the Zombie prefab.");
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(preview);
        }
    }

    private static void ConfigureFood(Transform crate, Material marker, PlayerHealthUI hud, CampManager camp, GameManager game)
    {
        TestInteractable existing = crate.GetComponent<TestInteractable>();
        if (existing != null)
            Undo.DestroyObjectImmediate(existing);

        Undo.RecordObject(crate.gameObject, SetupName);
        crate.name = "Food Crate";
        BoxCollider body = crate.GetComponentInChildren<BoxCollider>();
        Renderer lid = crate.Find("Crate Lid")?.GetComponent<Renderer>();
        if (lid != null)
        {
            Undo.RecordObject(lid, SetupName);
            lid.sharedMaterial = marker;
        }

        ConfigureCrate(crate.gameObject, body, "food crate", 0, 10, 0, hud, camp, game);
    }

    private static void CreateCrate(Transform parent, GameObject model, string name, Vector3 position, Material marker,
        int funding, int food, int medicine, PlayerHealthUI hud, CampManager camp, GameManager game)
    {
        GameObject box = (GameObject)PrefabUtility.InstantiatePrefab(model, parent);
        Undo.RegisterCreatedObjectUndo(box, SetupName);
        box.name = name;
        box.transform.position = position;
        BoxCollider body = box.GetComponent<BoxCollider>();
        Block("Supply Color Marker", box.transform, new Vector3(body.center.x, body.center.y + body.size.y * .5f, body.center.z),
            new Vector3(body.size.x * .88f, .055f, body.size.z * .86f), marker);
        ConfigureCrate(box, body, name.ToLowerInvariant(), funding, food, medicine, hud, camp, game);
    }

    private static void ConfigureCrate(GameObject root, BoxCollider body, string label, int funding, int food, int medicine,
        PlayerHealthUI hud, CampManager camp, GameManager game)
    {
        SupplyCrate crate = Undo.AddComponent<SupplyCrate>(root);
        Bind(crate, ("camp", camp), ("game", game), ("hud", hud));
        var settings = new SerializedObject(crate);
        settings.FindProperty("supplyName").stringValue = label;
        settings.FindProperty("funding").intValue = funding;
        settings.FindProperty("food").intValue = food;
        settings.FindProperty("medicine").intValue = medicine;
        settings.ApplyModifiedProperties();

        // Keep the baked floor underneath the crate. Removing it also removes the carved area.
        NavMeshObstacle obstacle = Undo.AddComponent<NavMeshObstacle>(body.gameObject);
        obstacle.shape = NavMeshObstacleShape.Box;
        obstacle.center = body.center;
        obstacle.size = body.size;
        obstacle.carving = true;
    }

    private static void BuildNotice(Transform checkpoint, TMP_FontAsset font, float floor)
    {
        RectTransform root = (RectTransform)New("Exploration Notice", checkpoint, typeof(RectTransform), typeof(Canvas)).transform;
        root.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        root.sizeDelta = new Vector2(535, 137);
        root.localScale = Vector3.one * .0042f;
        root.position = new Vector3(4.7f, floor + 1.86f, 7.55f);
        RectTransform background = Rect("Notice Background", root, new Vector2(.5f, .5f), Vector2.zero, root.sizeDelta);
        ImageColor(background, new Color32(31, 51, 53, 255));
        TMP_Text label = Label("Optional Objective", background, font, "OPTIONAL · RECOVER STREET SUPPLIES\nAvoid the infected. Return through the gate for safety.", 27, new Vector2(20, -14), new Vector2(495, 110));
        label.alignment = TextAlignmentOptions.MidlineLeft;
    }

    private static PlayerHealthUI BuildHud(Transform canvas, TMP_FontAsset font, PlayerHealth health)
    {
        RectTransform root = Stretch("Player Health HUD", canvas);
        root.SetAsFirstSibling();
        Image overlay = ImageColor(Stretch("Damage Flash", root), Color.clear);
        overlay.enabled = false;
        RectTransform panel = Rect("Health Panel", root, Vector2.one, new Vector2(-24, -180), new Vector2(390, 108));
        ImageColor(panel, new Color32(38, 53, 56, 240));
        TMP_Text healthValue = Label("Health Value", panel, font, "", 23, new Vector2(13, -7), new Vector2(364, 28));
        RectTransform track = Rect("Health Bar Track", panel, Vector2.up, new Vector2(13, -40), new Vector2(364, 11));
        ImageColor(track, new Color32(20, 33, 37, 255));
        Image fill = ImageColor(Stretch("Health Bar Fill", track), new Color32(123, 194, 143, 255));
        fill.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        TMP_Text prompt = Label("Heal Prompt", panel, font, "[H] Use camp medicine", 19, new Vector2(13, -57), new Vector2(364, 24));
        TMP_Text message = Label("Exploration Feedback", panel, font, "", 18, new Vector2(13, -80), new Vector2(364, 24));
        PlayerHealthUI hud = Undo.AddComponent<PlayerHealthUI>(root.gameObject);
        Bind(hud, ("player", health), ("panel", panel.gameObject), ("health", healthValue), ("healPrompt", prompt),
            ("feedback", message), ("fill", fill), ("damageOverlay", overlay));
        return hud;
    }

    private static Material GetMaterial(string name, Color color)
    {
        string path = $"{MaterialFolder}/{name}.mat";
        UnityEngine.Object existing = AssetDatabase.LoadMainAssetAtPath(path);
        if (existing != null)
            return existing as Material ?? throw new InvalidOperationException($"An unrelated asset occupies {path}.");

        var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.SetColor("_BaseColor", color);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static void Block(string name, Transform parent, Vector3 position, Vector3 scale, Material material, float pitch = 0f)
    {
        GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Undo.RegisterCreatedObjectUndo(block, SetupName);
        block.name = name;
        block.transform.SetParent(parent, false);
        block.transform.localPosition = position;
        block.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        block.transform.localScale = scale;
        UnityEngine.Object.DestroyImmediate(block.GetComponent<Collider>());
        block.GetComponent<Renderer>().sharedMaterial = material;
    }

    private static TMP_Text Label(string name, Transform parent, TMP_FontAsset font, string value, float size, Vector2 position, Vector2 dimensions)
    {
        RectTransform rect = Rect(name, parent, Vector2.up, position, dimensions);
        TMP_Text label = Undo.AddComponent<TextMeshProUGUI>(rect.gameObject);
        label.font = font;
        label.fontSize = size;
        label.color = new Color32(246, 244, 233, 255);
        label.text = value;
        label.raycastTarget = false;
        return label;
    }

    private static Image ImageColor(RectTransform rect, Color color)
    {
        Image image = Undo.AddComponent<Image>(rect.gameObject);
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
    {
        RectTransform rect = (RectTransform)New(name, parent, typeof(RectTransform)).transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    private static RectTransform Stretch(string name, Transform parent)
    {
        RectTransform rect = (RectTransform)New(name, parent, typeof(RectTransform)).transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    private static Transform Point(string name, Transform parent, Vector3 position)
    {
        Transform point = New(name, parent).transform;
        point.position = position;
        return point;
    }

    private static Transform Root(Scene scene, string name) =>
        scene.GetRootGameObjects().Single(root => root.name == $"===== {name} =====").transform;

    private static GameObject New(string name, Transform parent, params Type[] components) =>
        CampManagementSetup.NewObject(name, parent, components);

    private static void Bind(UnityEngine.Object target, params (string Field, UnityEngine.Object Value)[] references) =>
        CampManagementSetup.Bind(target, references);
}
