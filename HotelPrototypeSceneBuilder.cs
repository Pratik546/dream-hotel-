using UnityEditor;
using UnityEngine;
using TMPro;

public class HotelPrototypeSceneBuilder : MonoBehaviour
{
    private const string sceneName = "HotelPrototypeScene";

    [MenuItem("Prototype/Build Hotel Prototype Scene")]
    public static void BuildScene()
    {
        CreateRoot();
    }

    private static void CreateRoot()
    {
        GameObject root = new GameObject("HotelPrototypeRoot");

        CreateFloor(root.transform);
        CreateWalls(root.transform);
        CreateReception(root.transform);
        CreateKitchen(root.transform);
        CreateTables(root.transform);
        CreateHRDesk(root.transform);
        CreateUpgradeZones(root.transform);
        CreateSpawnPoints(root.transform);
        CreatePlayer(root.transform);
        CreateGuestPrefab(root.transform);
        CreateEmployeePrefab(root.transform);
        CreateGuestSpawner(root.transform);
        CreateEmployeeManager(root.transform);
        CreateNavMeshSurface(root.transform);
        CreateUI(root.transform);

        Debug.Log("Hotel prototype scene objects created. Assign references manually for Joystick, Animator, and Canvas if needed.");
    }

    private static void CreateFloor(Transform parent)
    {
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.name = "Floor";
        floor.transform.parent = parent;
        floor.transform.position = Vector3.zero;
        floor.transform.localScale = new Vector3(2.5f, 1f, 2.5f);
        floor.GetComponent<Renderer>().material.color = new Color(0.8f, 0.8f, 0.8f);
        floor.layer = LayerMask.NameToLayer("Default");
        floor.AddComponent<MeshCollider>().convex = false;
    }

    private static void CreateWalls(Transform parent)
    {
        float wallHeight = 2.5f;
        float wallThickness = 0.3f;
        float roomSize = 25f;

        CreateWall(parent, new Vector3(0f, wallHeight / 2f, roomSize / 2f + wallThickness / 2f), new Vector3(roomSize, wallHeight, wallThickness));
        CreateWall(parent, new Vector3(0f, wallHeight / 2f, -roomSize / 2f - wallThickness / 2f), new Vector3(roomSize, wallHeight, wallThickness));
        CreateWall(parent, new Vector3(roomSize / 2f + wallThickness / 2f, wallHeight / 2f, 0f), new Vector3(wallThickness, wallHeight, roomSize + wallThickness * 2f));
        CreateWall(parent, new Vector3(-roomSize / 2f - wallThickness / 2f, wallHeight / 2f, 0f), new Vector3(wallThickness, wallHeight, roomSize + wallThickness * 2f));
    }

    private static void CreateWall(Transform parent, Vector3 position, Vector3 scale)
    {
        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = "Wall";
        wall.transform.parent = parent;
        wall.transform.position = position;
        wall.transform.localScale = scale;
        wall.GetComponent<Renderer>().material.color = new Color(0.4f, 0.4f, 0.4f);
    }

    private static void CreateReception(Transform parent)
    {
        GameObject reception = GameObject.CreatePrimitive(PrimitiveType.Cube);
        reception.name = "ReceptionDesk";
        reception.transform.parent = parent;
        reception.transform.position = new Vector3(-6f, 0.75f, 6f);
        reception.transform.localScale = new Vector3(6f, 1.5f, 2f);
        reception.GetComponent<Renderer>().material.color = new Color(0.35f, 0.2f, 0.6f);

        GameObject trigger = CreateTrigger("ReceptionTrigger", new Vector3(-6f, 1f, 8f), new Vector3(4f, 2f, 4f), parent);
        ReceptionDesk receptionDesk = trigger.AddComponent<ReceptionDesk>();
        receptionDesk.statusText = CreateTextMesh(trigger.transform, "Reception\nWaiting", 1f);
        trigger.GetComponent<BoxCollider>().isTrigger = true;
    }

    private static void CreateKitchen(Transform parent)
    {
        GameObject kitchen = GameObject.CreatePrimitive(PrimitiveType.Cube);
        kitchen.name = "KitchenCounter";
        kitchen.transform.parent = parent;
        kitchen.transform.position = new Vector3(6f, 0.75f, 6f);
        kitchen.transform.localScale = new Vector3(6f, 1.5f, 2f);
        kitchen.GetComponent<Renderer>().material.color = new Color(0.6f, 0.35f, 0.15f);

        GameObject trigger = CreateTrigger("FoodPrepZone", new Vector3(6f, 1f, 8f), new Vector3(4f, 2f, 4f), parent);
        FoodPrepZone prepZone = trigger.AddComponent<FoodPrepZone>();
        prepZone.hintText = CreateTextMesh(trigger.transform, "Food Prep\nPress E", 1f);
        trigger.GetComponent<BoxCollider>().isTrigger = true;
    }

    private static void CreateTables(Transform parent)
    {
        CreateTableSet(parent, new Vector3(-6f, 0f, -5f));
        CreateTableSet(parent, new Vector3(6f, 0f, -5f));
    }

    private static void CreateTableSet(Transform parent, Vector3 center)
    {
        GameObject table = GameObject.CreatePrimitive(PrimitiveType.Cube);
        table.name = "Table";
        table.transform.parent = parent;
        table.transform.position = center + new Vector3(0f, 0.45f, 0f);
        table.transform.localScale = new Vector3(3f, 0.9f, 2f);
        table.GetComponent<Renderer>().material.color = new Color(0.7f, 0.5f, 0.3f);

        for (int i = 0; i < 4; i++)
        {
            Vector3 offset = new Vector3((i < 2 ? -1f : 1f), 0f, (i % 2 == 0 ? -1f : 1f));
            GameObject chair = GameObject.CreatePrimitive(PrimitiveType.Cube);
            chair.name = $"Chair_{i + 1}";
            chair.transform.parent = parent;
            chair.transform.position = center + offset * 0.9f + new Vector3(0f, 0.25f, 0f);
            chair.transform.localScale = new Vector3(0.6f, 0.5f, 0.4f);
            chair.GetComponent<Renderer>().material.color = new Color(0.25f, 0.25f, 0.25f);
        }

        GameObject tableSpot = new GameObject("TablePoint");
        tableSpot.transform.parent = parent;
        tableSpot.transform.position = center + new Vector3(0f, 0f, 0f);
        tableSpot.AddComponent<TableSpot>();
    }

    private static void CreateHRDesk(Transform parent)
    {
        GameObject hrDesk = GameObject.CreatePrimitive(PrimitiveType.Cube);
        hrDesk.name = "HRDesk";
        hrDesk.transform.parent = parent;
        hrDesk.transform.position = new Vector3(-10f, 0.75f, 0f);
        hrDesk.transform.localScale = new Vector3(4f, 1.5f, 2f);
        hrDesk.GetComponent<Renderer>().material.color = new Color(0.15f, 0.5f, 0.8f);

        GameObject trigger = CreateTrigger("HRTrigger", new Vector3(-10f, 1f, 2f), new Vector3(4f, 2f, 4f), parent);
        HRDesk hrDeskScript = trigger.AddComponent<HRDesk>();
        hrDeskScript.hintText = CreateTextMesh(trigger.transform, "HR Desk\nHire E", 1f);
        trigger.GetComponent<BoxCollider>().isTrigger = true;
    }

    private static void CreateUpgradeZones(Transform parent)
    {
        CreateUpgradeZone(parent, new Vector3(-14f, 0f, -6f), "MoveSpeedZone", UpgradeType.MoveSpeed);
        CreateUpgradeZone(parent, new Vector3(-14f, 0f, -2f), "CarryZone", UpgradeType.CarryCapacity);
        CreateUpgradeZone(parent, new Vector3(-14f, 0f, 2f), "ProfitZone", UpgradeType.Profit);
    }

    private static void CreateUpgradeZone(Transform parent, Vector3 position, string name, UpgradeType type)
    {
        GameObject zone = GameObject.CreatePrimitive(PrimitiveType.Cube);
        zone.name = name;
        zone.transform.parent = parent;
        zone.transform.position = position + new Vector3(0f, 0.25f, 0f);
        zone.transform.localScale = new Vector3(3f, 0.5f, 3f);
        zone.GetComponent<Renderer>().material.color = new Color(0.3f, 0.7f, 0.3f);

        GameObject trigger = CreateTrigger(name + "Trigger", position + new Vector3(0f, 1f, 0f), new Vector3(3f, 2f, 3f), parent);
        UpgradeZone upgradeZone = trigger.AddComponent<UpgradeZone>();
        upgradeZone.upgradeType = type;
        upgradeZone.priceText = CreateTextMesh(trigger.transform, $"{type}\n$50\nPress E", 1f);
        trigger.GetComponent<BoxCollider>().isTrigger = true;
    }

    private static void CreateSpawnPoints(Transform parent)
    {
        CreatePoint(parent, "GuestSpawnPoint", new Vector3(0f, 0.2f, 12f));
        CreatePoint(parent, "QueuePoint_1", new Vector3(-4f, 0.2f, 9f));
        CreatePoint(parent, "QueuePoint_2", new Vector3(-2f, 0.2f, 9f));
        CreatePoint(parent, "QueuePoint_3", new Vector3(0f, 0.2f, 9f));
        CreatePoint(parent, "TablePoint_1", new Vector3(-6f, 0.2f, -5f));
        CreatePoint(parent, "TablePoint_2", new Vector3(6f, 0.2f, -5f));
        CreatePoint(parent, "ExitPoint", new Vector3(0f, 0.2f, -12f));
    }

    private static void CreatePlayer(Transform parent)
    {
        GameObject player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        player.name = "Player";
        player.transform.parent = parent;
        player.transform.position = new Vector3(0f, 1f, 0f);
        player.transform.localScale = Vector3.one * 1f;
        player.tag = "Player";

        CharacterController controller = player.AddComponent<CharacterController>();
        controller.height = 2f;
        controller.radius = 0.4f;
        controller.center = new Vector3(0f, 1f, 0f);

        PlayerController playerController = player.AddComponent<PlayerController>();
        playerController.moveSpeed = 5f;
        playerController.rotationSpeed = 12f;
        playerController.animator = null; // Assign animator manually if you add one

        player.AddComponent<Rigidbody>().isKinematic = true;

        PlayerUpgradeStats upgradeStats = player.AddComponent<PlayerUpgradeStats>();
        playerController.upgradeStats = upgradeStats;
        playerController.moveSpeed = upgradeStats.moveSpeed;

        GameObject stackPoint = new GameObject("StackPoint");
        stackPoint.transform.parent = player.transform;
        stackPoint.transform.localPosition = new Vector3(0f, 1.8f, 0f);

        StackManager stackManager = player.AddComponent<StackManager>();
        stackManager.stackPoint = stackPoint.transform;
        stackManager.maxStack = 5;
        stackManager.platePrefab = CreatePlatePrefab(parent);

        CreatePoint(parent, "PlayerUpgradeArea", new Vector3(-14f, 0.2f, -10f));
    }

    private static void CreateGuestPrefab(Transform parent)
    {
        GameObject guestPrefab = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        guestPrefab.name = "GuestPrefab";
        guestPrefab.transform.parent = parent;
        guestPrefab.transform.localScale = new Vector3(0.75f, 1.5f, 0.75f);

        guestPrefab.AddComponent<UnityEngine.AI.NavMeshAgent>();
        guestPrefab.AddComponent<GuestAI>();
        guestPrefab.SetActive(false);
    }

    private static void CreateEmployeePrefab(Transform parent)
    {
        GameObject employee = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        employee.name = "EmployeePrefab";
        employee.transform.parent = parent;
        employee.transform.localScale = new Vector3(0.75f, 1.5f, 0.75f);
        employee.AddComponent<EmployeeWorker>();
        employee.SetActive(false);
    }

    private static void CreateGuestSpawner(Transform parent)
    {
        GameObject spawnerObject = new GameObject("GuestSpawner");
        spawnerObject.transform.parent = parent;

        GuestSpawner spawner = spawnerObject.AddComponent<GuestSpawner>();
        spawner.spawnPoint = GameObject.Find("GuestSpawnPoint")?.transform;
        spawner.exitPoint = GameObject.Find("ExitPoint")?.transform;

        var queueObjects = new[]
        {
            GameObject.Find("QueuePoint_1"),
            GameObject.Find("QueuePoint_2"),
            GameObject.Find("QueuePoint_3")
        };
        spawner.queuePoints = System.Array.ConvertAll(queueObjects, item => item != null ? item.transform : null);

        var tableObjects = new[]
        {
            GameObject.Find("TablePoint_1"),
            GameObject.Find("TablePoint_2")
        };
        spawner.tablePoints = System.Array.ConvertAll(tableObjects, item => item != null ? item.transform : null);
        spawner.guestPrefabs = new[] { GameObject.Find("GuestPrefab") };
    }

    private static void CreateEmployeeManager(Transform parent)
    {
        GameObject managerObject = new GameObject("EmployeeManager");
        managerObject.transform.parent = parent;
        EmployeeManager manager = managerObject.AddComponent<EmployeeManager>();
        manager.employeePrefab = GameObject.Find("EmployeePrefab");
        manager.employeeSpawnPoint = CreatePoint(parent, "EmployeeSpawnPoint", new Vector3(-10f, 0.2f, -4f));
        manager.maxEmployees = 3;
    }

    private static void CreateNavMeshSurface(Transform parent)
    {
        GameObject surfaceObject = new GameObject("NavMeshSurface");
        surfaceObject.transform.parent = parent;
        NavMeshSurfaceManager surface = surfaceObject.AddComponent<NavMeshSurfaceManager>();
        surface.buildOnStart = true;
        surface.buildBoundsSize = new Vector3(60f, 10f, 60f);
    }

    private static void CreateUI(Transform parent)
    {
        GameObject canvasObject = new GameObject("UI_Canvas");
        canvasObject.transform.parent = parent;
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasObject.AddComponent<UnityEngine.UI.CanvasScaler>();
        canvasObject.AddComponent<UnityEngine.UI.GraphicRaycaster>();

        GameObject cashTextGO = new GameObject("CashText");
        cashTextGO.transform.parent = canvasObject.transform;
        var cashText = cashTextGO.AddComponent<TextMeshProUGUI>();
        cashText.text = "Cash: $100";
        cashText.alignment = TextAlignmentOptions.TopLeft;
        RectTransform cashRect = cashTextGO.GetComponent<RectTransform>();
        cashRect.anchorMin = new Vector2(0f, 1f);
        cashRect.anchorMax = new Vector2(0f, 1f);
        cashRect.anchoredPosition = new Vector2(120f, -40f);
        cashRect.sizeDelta = new Vector2(300f, 50f);

        GameObject levelTextGO = new GameObject("LevelText");
        levelTextGO.transform.parent = canvasObject.transform;
        var levelText = levelTextGO.AddComponent<TextMeshProUGUI>();
        levelText.text = "Level: 1";
        levelText.alignment = TextAlignmentOptions.TopLeft;
        RectTransform levelRect = levelTextGO.GetComponent<RectTransform>();
        levelRect.anchorMin = new Vector2(0f, 1f);
        levelRect.anchorMax = new Vector2(0f, 1f);
        levelRect.anchoredPosition = new Vector2(120f, -80f);
        levelRect.sizeDelta = new Vector2(300f, 50f);

        GameObject settingsTextGO = new GameObject("SettingsText");
        settingsTextGO.transform.parent = canvasObject.transform;
        var settingsText = settingsTextGO.AddComponent<TextMeshProUGUI>();
        settingsText.text = "Settings";
        settingsText.alignment = TextAlignmentOptions.TopRight;
        RectTransform settingsRect = settingsTextGO.GetComponent<RectTransform>();
        settingsRect.anchorMin = new Vector2(1f, 1f);
        settingsRect.anchorMax = new Vector2(1f, 1f);
        settingsRect.anchoredPosition = new Vector2(-120f, -40f);
        settingsRect.sizeDelta = new Vector2(200f, 50f);

        GameObject managerGO = new GameObject("EconomyManager");
        managerGO.transform.parent = parent;
        EconomyManager economy = managerGO.AddComponent<EconomyManager>();
        economy.cashText = cashText;
        economy.levelText = levelText;
        economy.settingsText = settingsText;
    }

    private static GameObject CreatePlatePrefab(Transform parent)
    {
        GameObject plate = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        plate.name = "PlatePrefab";
        plate.transform.parent = parent;
        plate.transform.localScale = new Vector3(0.3f, 0.05f, 0.3f);
        plate.GetComponent<Renderer>().material.color = Color.white;
        plate.SetActive(false);
        return plate;
    }

    private static GameObject CreateTrigger(string name, Vector3 position, Vector3 scale, Transform parent)
    {
        GameObject trigger = new GameObject(name);
        trigger.transform.parent = parent;
        trigger.transform.position = position;
        BoxCollider collider = trigger.AddComponent<BoxCollider>();
        collider.size = scale;
        collider.isTrigger = true;
        return trigger;
    }

    private static TextMesh CreateTextMesh(Transform parent, string text, float size)
    {
        GameObject textObject = new GameObject("TextMesh");
        textObject.transform.parent = parent;
        textObject.transform.localPosition = Vector3.up * 2f;
        TextMesh textMesh = textObject.AddComponent<TextMesh>();
        textMesh.text = text;
        textMesh.fontSize = 32;
        textMesh.characterSize = size;
        textMesh.anchor = TextAnchor.MiddleCenter;
        return textMesh;
    }

    private static Transform CreatePoint(Transform parent, string name, Vector3 position)
    {
        GameObject point = new GameObject(name);
        point.transform.parent = parent;
        point.transform.position = position;
        return point.transform;
    }
}
