using System.Collections;
using System.Collections.Generic;
using Language.Lua;
using PixelCrushers;

#if UNITY_EDITOR
using TreeEditor;
using Unity.VisualScripting;
using UnityEditor;
using UnityEditor.Tilemaps;

#endif
using UnityEngine;
#if UNITY_IOS
using UnityEngine.SocialPlatforms.GameCenter;
#endif
using UnityEngine.Tilemaps;
using UnityEngine.Video;

#if UNITY_EDITOR
using static UnityEditor.PlayerSettings;
#endif

public class WalkerGenerator : MonoBehaviour
{
    [System.Serializable]
    public class TileSaveData
    {
        public string layerName; // e.g., "wallTileMap", "roofTileMap"
        public Vector2Int position;
        public string tileName; // Name or ID to identify the tile
    }
    public List<TileSaveData> savedTileData = new List<TileSaveData>();

    public enum Grid { FLOOR, WALL, EMPTY, DOOR, ROAD, SIDEWALK, HOUSE, HOUSEu, PATH, TUNNEL, GRASS, ITEM, SOLID, TREE, TREEu, OBSTACLE, OBSTACLEu, RIVER }
    [Header("Parent Objects")]
    [SerializeField] private Transform mapRoot;
    [SerializeField] private Transform spawnedObjectsRoot;
    [Header("Tilemaps")]
    [SerializeField] private Tilemap floorTileMap; // Floor tiles
    [SerializeField] private Tilemap tallGrassTileMap;
    [SerializeField] private Tilemap wallTileMap; // House walls
    [SerializeField] private Tilemap roofTileMap;
    [SerializeField] private Tilemap itemsTileMap;
    [SerializeField] private Tilemap solidObjectsTileMap;
    [SerializeField] private Tilemap doorTileMap;
    [SerializeField] private Tilemap roadTileMap;
    [SerializeField] private Tilemap mapWallTileMap;
    [SerializeField] private Tilemap pathTileMap;
    [SerializeField] private Tilemap backgroundItemsMap;
    [SerializeField] private Tilemap roadTunnelEntranceMap;
    [SerializeField] private Tilemap leafTileMap;
    [SerializeField] private Tilemap rootTileMap;
    [SerializeField] private Tilemap nonCollisionLowTileMap;
    [SerializeField] private Tilemap nonCollisionHighTileMap;
    [SerializeField] private Tilemap nonCollisionLowTileMap2;
    [SerializeField] private Tilemap riverTileMap;

    [Header("Road Config")]
    [SerializeField] private int RoadWidth = 1; // How wide the road is (center strip)
    [SerializeField] private int SidewalkWidth = 1; // Width on each side


    [Header("River Tiles")]
    [SerializeField] private TileBase riverHorizontal;
    [SerializeField] private TileBase riverVertical;

    [SerializeField] private TileBase riverCorner;
    [Header("Road Tiles")]
    [SerializeField] private Tile RoadMiddle;
    [SerializeField] private Tile CrossRoad;
    [SerializeField] private Tile Sidewalk;
    public TileBase EastRoadTunnelEntrance;
    public TileBase WestRoadTunnelEntrance;
    public TileBase SouthRoadTunnelEntrance;
    public TileBase NorthRoadTunnelEntrance;
    [SerializeField] private Tile RoadTunnel;
    [SerializeField] private bool isGateTeleport = false;
    [SerializeField] private bool isNormalStreet = false;
    public Vector2Int lastEntryDirection;
    [SerializeField] private bool isShoreline = false;
    [SerializeField] private bool hasRiver = false;

    [Header("Transition Tiles")]
    [SerializeField] private Tile TransitionUp;
    [SerializeField] private Tile TransitionDown;
    [SerializeField] private Tile TransitionLeft;
    [SerializeField] private Tile TransitionRight;
    [SerializeField] private Tile CornerNW;
    [SerializeField] private Tile CornerNE;
    [SerializeField] private Tile CornerSW;
    [SerializeField] private Tile CornerSE;
    [SerializeField] private bool EnableNorthSouthRoads = true;
    [SerializeField] private bool EnableEastWestRoads = true;
    [SerializeField] private bool EnableSidewalks = true;

    [Header("Basic Tiles")]
    [SerializeField] private Tile Path;
    [SerializeField] private List<WeightedItem<Tile>> floorTiles;
    [SerializeField] private List<WeightedItem<Tile>> wallTiles;
    [SerializeField] private List<WeightedItem<Tile>> TallGrass;

    [Header("Grass Variants")]
    [SerializeField] private List<GrassByFloor> grassByFloor;

    [System.Serializable]
    public class GrassByFloor
    {
        public Tile floorTile;
        public List<WeightedItem<TileBase>> grassTile;
    }

    [Header("House Prefabs (HouseTileData SO)")]
    [SerializeField] private List<WeightedItem<HouseTileData>> HousePrefabs;

    [Header("Items & NPCs")]
    [SerializeField] private List<WeightedItem<Tile>> ObstacleTiles;
    [SerializeField] private List<WeightedItem<TileBase>> AnimatedObstacleTiles;
    [SerializeField] private List<WeightedItem<Tile>> Tidepools;
    [SerializeField] private List<WeightedItem<TileBase>> Puddles;
    [SerializeField] private List<WeightedItem<Tile>> BackgroundItemTiles;
    [SerializeField] private List<WeightedItem<GameObject>> NPCPrefabs;
    [SerializeField] private List<WeightedItem<GameObject>> ItemPrefabs;
    [SerializeField] private List<WeightedItem<TreeTileData>> TreePrefabs;
    [SerializeField] private List<WeightedItem<ObstacleTileData>> MultipleTileObstaclePrefabs;

    [Header("Generation Settings")]
    [SerializeField] private int MapWidth = 300;
    [SerializeField] private int MapHeight = 300;
    [SerializeField] private int MaximumWalkers = 100;
    [SerializeField] private float FillPercentage = 0.4f;
    [SerializeField] private float WaitTime = 0.01f;

    [SerializeField] int minClusters = 3;
    [SerializeField] int maxClusters = 6;

    [SerializeField] int minClusterWidth = 8;
    [SerializeField] int maxClusterWidth = 16;

    [SerializeField] int minClusterHeight = 8;
    [SerializeField] int maxClusterHeight = 16;

    [SerializeField] float clusterFillPercent = 0.25f;

    [Header("Procedural Layout Variation")]
    [Range(0f, 1f)] [SerializeField] private float townLayoutChance = 0.4f;
    [Range(0.1f, 1f)] [SerializeField] private float compactClusterFillMultiplier = 0.55f;
    [Min(8)] [SerializeField] private int townRadius = 26;
    [Range(1f, 4f)] [SerializeField] private float townHouseMultiplier = 2f;
    [Min(0)] [SerializeField] private int extraRouteCount = 2;
    [Header("Route Surroundings")]
    [Min(1)] [SerializeField] private int compactRouteFloorWidth = 3;
    [Min(1)] [SerializeField] private int townRouteFloorWidth = 9;
    [Range(0, 4)] [SerializeField] private int routeEdgeVariation = 2;
    [Header("Wilderness Variation")]
    [Range(0f, 1f)] [SerializeField] private float wildernessChance = 0.2f;
    [Min(0.1f)] [SerializeField] private float wildernessTreeMultiplier = 2f;
    [Min(0.1f)] [SerializeField] private float wildernessGrassPatchCountMultiplier = 2f;
    [Min(0.1f)] [SerializeField] private float wildernessGrassPatchSizeMultiplier = 1.5f;
    [Min(0.1f)] [SerializeField] private float wildernessClusterCountMultiplier = 1.5f;
    [Range(0.25f, 1f)] [SerializeField] private float wildernessClusterSizeMultiplier = 0.75f;
    private bool useTownLayout;
    private bool isWildernessMap;
    private Vector2Int townCenter;
    private HashSet<Vector2Int> townFloorCells = new HashSet<Vector2Int>();
    private int housesToPlace;

    private Grid[,] gridHandler;
    private List<WalkerObject> Walkers;
    private readonly List<GameObject> spawnedNPCs = new List<GameObject>();
    private int TileCount = 0;
    private List<WalkerCluster> clusters;
    [SerializeField] private int NumberOfHouses = 5;
    [SerializeField] private int NumberOfTrees = 5;

    // For NPC and item placement
    [SerializeField] private int NumberOfNPCs = 10;
    [SerializeField] private int NumberOfObtainableItems = 10;
    [SerializeField] private int NumberOfAnimatedObstacles = 5;
    [SerializeField] private int NumberOfItems = 15;
    [SerializeField] private int NumberOfMTItems = 15;
    [SerializeField] private int NumberOfBackgroundItems = 15;
    [SerializeField] private int grassPatchSize = 10;
    [SerializeField] private int grassPatchCount = 10;
    [SerializeField] private int tidepoolCount = 10;
    [SerializeField] private int puddleCount = 10;

    public VideoClip videoForThisMap;

    public static VideoClip SelectedVideoClip;

    // Tilemaps
    public Tilemap FloorTileMap => floorTileMap;
    public Tilemap TallGrassTileMap => tallGrassTileMap;
    public Tilemap WallTileMap => wallTileMap;
    public Tilemap RoofTileMap => roofTileMap;
    public Tilemap ItemsTileMap => ItemsTileMap;
    public Tilemap SolidObjectsTileMap => SolidObjectsTileMap;
    public Tilemap DoorTileMap => doorTileMap;
    public Tilemap RoadTileMap => roadTileMap;
    public Tilemap MapWallTileMap => mapWallTileMap;
    public Tilemap PathTileMap => pathTileMap;
    public Tilemap RoadTunnelEntranceMap => roadTunnelEntranceMap;

    // Road Config
    public int RoadWidthValue => RoadWidth;
    public int SidewalkWidthValue => SidewalkWidth;
    public Vector2Int LastEntryDirection => lastEntryDirection;
    // Road Tiles
    public Tile RoadMiddleTile => RoadMiddle;
    public Tile CrossRoadTile => CrossRoad;
    public Tile SidewalkTile => Sidewalk;
    public TileBase EastRoadTunnelEntranceTile => EastRoadTunnelEntrance;
    public TileBase WestRoadTunnelEntranceTile => WestRoadTunnelEntrance;
    public TileBase SouthRoadTunnelEntranceTile => SouthRoadTunnelEntrance;
    public TileBase NorthRoadTunnelEntranceTile => NorthRoadTunnelEntrance;
    public Tile RoadTunnelTile => RoadTunnel;
    public bool IsGateTeleport => isGateTeleport;

    // Transition Tiles
    public Tile TransitionUpTile => TransitionUp;
    public Tile TransitionDownTile => TransitionDown;
    public Tile TransitionLeftTile => TransitionLeft;
    public Tile TransitionRightTile => TransitionRight;
    public Tile CornerNWTile => CornerNW;
    public Tile CornerNETile => CornerNE;
    public Tile CornerSWTile => CornerSW;
    public Tile CornerSETile => CornerSE;
    public bool EnableNorthSouthRoadsValue => EnableNorthSouthRoads;
    public bool EnableEastWestRoadsValue => EnableEastWestRoads;
    public bool EnableSidewalksValue => EnableSidewalks;

    // Basic Tiles
    public Tile PathTile => Path;
    public List<WeightedItem<Tile>> FloorTilesList => floorTiles;
    public List<WeightedItem<Tile>> WallTilesList => wallTiles;
    public List<WeightedItem<Tile>> TallGrassTile => TallGrass;

    // House Prefabs
    public List<WeightedItem<HouseTileData>> HousePrefabsList => HousePrefabs;

    // Items & NPCs
    public List<WeightedItem<Tile>> ItemTilesList => ObstacleTiles;
    public List<WeightedItem<Tile>> BackgroundItemTilesList => BackgroundItemTiles;
    public List<WeightedItem<GameObject>> NPCPrefabsList => NPCPrefabs;
    public List<WeightedItem<GameObject>> ItemPrefabsList => ItemPrefabs;
    public List<WeightedItem<ObstacleTileData>> MultipleItemTilesList => MultipleTileObstaclePrefabs;

    // Generation Settings
    public int MapWidthValue => MapWidth;
    public int MapHeightValue => MapHeight;
    public int MaximumWalkersValue => MaximumWalkers;
    public float FillPercentageValue => FillPercentage;
    public float WaitTimeValue => WaitTime;

    // Other Settings
    public int NumberOfHousesValue => NumberOfHouses;
    public int NumberOfNPCsValue => NumberOfNPCs;
    public int NumberOfObtainableItemsValue => NumberOfObtainableItems;
    public int NumberOfItemsValue => NumberOfItems;
    public int NumberOfBackgroundItemsValue => NumberOfBackgroundItems;
    public int GrassPatchSizeValue => grassPatchSize;
    public int GrassPatchCountValue => grassPatchCount;

    private Dictionary<Vector2Int, TunnelTeleportData> tunnelTeleportPoints = new Dictionary<Vector2Int, TunnelTeleportData>();

    public bool HasGeneratedTunnelGates => tunnelTeleportPoints.Count > 0;

    public bool TryGetTunnelTeleportData(Vector3Int tilePosition, out TunnelTeleportData teleportData)
    {
        return tunnelTeleportPoints.TryGetValue(new Vector2Int(tilePosition.x, tilePosition.y), out teleportData);
    }

    public bool TryGetWalkableArrival(Vector2Int desiredPosition, out Vector2Int arrivalPosition)
    {
        arrivalPosition = desiredPosition;
        if (gridHandler == null || gridHandler.GetLength(0) != MapWidth || gridHandler.GetLength(1) != MapHeight)
            return false;

        if (!InBounds(desiredPosition))
            return false;

        Grid cell = gridHandler[desiredPosition.x, desiredPosition.y];
        return cell == Grid.ROAD || cell == Grid.FLOOR || cell == Grid.PATH || cell == Grid.SIDEWALK || cell == Grid.GRASS;
    }

    public bool CanGenerateMapWithSelection(WorldMapManager.MixedMapSelection selection, Vector2Int entryDirection)
    {
        if (selection == null || selection.primary == null)
            return false;

        MapPreset preset = selection.primary;
        if (preset.MapWidth < 12 || preset.MapHeight < 12 || preset.RoadMiddle == null || preset.FloorTiles == null || preset.FloorTiles.Count == 0)
            return false;

        Vector2Int exitDirection = -NormalizeDirection(entryDirection);
        TileBase entranceTile = exitDirection == Vector2Int.up ? preset.NorthRoadTunnelEntrance
            : exitDirection == Vector2Int.down ? preset.SouthRoadTunnelEntrance
            : exitDirection == Vector2Int.left ? preset.WestRoadTunnelEntrance
            : preset.EastRoadTunnelEntrance;

        return entranceTile != null && preset.FloorTiles.Exists(item => item != null && item.item != null);
    }

    public void GenerateMapWithPreset(MapPreset preset)
    {
        if (preset == null)
        {
            Debug.LogWarning("GenerateMapWithPreset called with null preset.");
            return;
        }

        ApplyPresetData(preset);
        InitializeGrid(); // reset grid before generation
        SelectedVideoClip = videoForThisMap;

        Debug.Log("Video selected: " + (SelectedVideoClip != null ? SelectedVideoClip.name : "None"));
    }

    public void GenerateMapWithSelection(WorldMapManager.MixedMapSelection selection)
    {
        if (selection == null || selection.primary == null)
        {
            Debug.LogWarning("GenerateMapWithSelection called with invalid selection.");
            return;
        }

        MapPreset presetToUse = selection.primary;
        if (selection.isMixed && selection.secondary != null)
        {
            presetToUse = CreateBlendedPreset(selection.primary, selection.secondary, selection.primaryRatio, selection.secondaryRatio);
        }

        GenerateMapWithPreset(presetToUse);
    }

    private void ApplyPresetData(MapPreset preset)
    {
        videoForThisMap = preset.videoForThisMap;
        MapWidth = preset.MapWidth;
        MapHeight = preset.MapHeight;
        MaximumWalkers = preset.MaximumWalkers;
        FillPercentage = preset.FillPercentage;
        WaitTime = preset.WaitTime;

        minClusters = preset.minClusters;
        maxClusters = preset.maxClusters;
        minClusterWidth = preset.minClusterWidth;
        maxClusterWidth = preset.maxClusterWidth;
        minClusterHeight = preset.minClusterHeight;
        maxClusterHeight = preset.maxClusterHeight;
        clusterFillPercent = preset.clusterFillPercent;
        townLayoutChance = preset.townLayoutChance;
        compactClusterFillMultiplier = preset.compactClusterFillMultiplier;
        townRadius = preset.townRadius;
        townHouseMultiplier = preset.townHouseMultiplier;
        extraRouteCount = preset.extraRouteCount;
        compactRouteFloorWidth = preset.compactRouteFloorWidth;
        townRouteFloorWidth = preset.townRouteFloorWidth;
        routeEdgeVariation = preset.routeEdgeVariation;
        wildernessChance = preset.wildernessChance;
        wildernessTreeMultiplier = preset.wildernessTreeMultiplier;
        wildernessGrassPatchCountMultiplier = preset.wildernessGrassPatchCountMultiplier;
        wildernessGrassPatchSizeMultiplier = preset.wildernessGrassPatchSizeMultiplier;
        wildernessClusterCountMultiplier = preset.wildernessClusterCountMultiplier;
        wildernessClusterSizeMultiplier = preset.wildernessClusterSizeMultiplier;

        HousePrefabs = new List<WeightedItem<HouseTileData>>(preset.HousePrefabs);

        Path = preset.Path;
        floorTiles = new List<WeightedItem<Tile>>(preset.FloorTiles);
        wallTiles = new List<WeightedItem<Tile>>(preset.WallTiles);
        TallGrass = preset.TallGrass;
        RoadMiddle = preset.RoadMiddle;
        Sidewalk = preset.Sidewalk;
        CrossRoad = preset.CrossRoad;
        WestRoadTunnelEntrance = preset.WestRoadTunnelEntrance;
        EastRoadTunnelEntrance = preset.EastRoadTunnelEntrance;
        NorthRoadTunnelEntrance = preset.NorthRoadTunnelEntrance;
        SouthRoadTunnelEntrance = preset.SouthRoadTunnelEntrance;
        RoadTunnel = preset.RoadTunnel;
        isGateTeleport = preset.isGateTeleport;
        isNormalStreet = preset.isNormalStreet;
        isShoreline = preset.isShoreline;
        hasRiver = preset.hasRiver;

        riverHorizontal = preset.riverHorizontal;
        riverVertical = preset.riverVertical;
        riverCorner = preset.riverCorner;

        TransitionUp = preset.TransitionUp;
        TransitionDown = preset.TransitionDown;
        TransitionLeft = preset.TransitionLeft;
        TransitionRight = preset.TransitionRight;
        CornerNW = preset.CornerNW;
        CornerNE = preset.CornerNE;
        CornerSW = preset.CornerSW;
        CornerSE = preset.CornerSE;
        EnableNorthSouthRoads = preset.EnableNorthSouthRoads;
        EnableEastWestRoads = preset.EnableEastWestRoads;
        EnableSidewalks = preset.EnableSidewalks;

        grassByFloor = new List<GrassByFloor>(preset.grassByFloor);
        ObstacleTiles = new List<WeightedItem<Tile>>(preset.ObstacleTiles);
        AnimatedObstacleTiles = new List<WeightedItem<TileBase>>(preset.AnimatedObstacleTiles);
        BackgroundItemTiles = new List<WeightedItem<Tile>>(preset.BackgroundItemTiles);
        NPCPrefabs = new List<WeightedItem<GameObject>>(preset.NPCPrefabs);
        ItemPrefabs = new List<WeightedItem<GameObject>>(preset.ItemPrefabs);
        MultipleTileObstaclePrefabs = new List<WeightedItem<ObstacleTileData>>(preset.MultipleItemObstaclePrefabs);
        TreePrefabs = new List<WeightedItem<TreeTileData>>(preset.TreePrefabs);
        Tidepools = new List<WeightedItem<Tile>>(preset.Tidepools);
        Puddles = new List<WeightedItem<TileBase>>(preset.Puddles);

        NumberOfTrees = preset.NumberOfTrees;
        NumberOfHouses = preset.NumberOfHouses;
        NumberOfObtainableItems = preset.NumberOfObtainableItems;
        NumberOfNPCs = preset.NumberOfNPCs;
        NumberOfItems = preset.NumberOfObstacles;
        NumberOfAnimatedObstacles = preset.NumberOfAnimatedObstacles;
        NumberOfMTItems = preset.NumberOfMTObstacles;
        NumberOfBackgroundItems = preset.NumberOfBackgroundItems;
        grassPatchSize = preset.grassPatchSize;
        grassPatchCount = preset.grassPatchCount;
        tidepoolCount = preset.tidepoolCount;
        puddleCount = preset.puddleCount;
    }

    private MapPreset CreateBlendedPreset(MapPreset primary, MapPreset secondary, float primaryRatio, float secondaryRatio)
    {
        var blendedPreset = ScriptableObject.CreateInstance<MapPreset>();

        blendedPreset.MapWidth = primary.MapWidth;
        blendedPreset.MapHeight = primary.MapHeight;
        blendedPreset.MaximumWalkers = primary.MaximumWalkers;
        blendedPreset.FillPercentage = primary.FillPercentage;
        blendedPreset.WaitTime = primary.WaitTime;
        blendedPreset.minClusters = primary.minClusters;
        blendedPreset.maxClusters = primary.maxClusters;
        blendedPreset.minClusterWidth = primary.minClusterWidth;
        blendedPreset.maxClusterWidth = primary.maxClusterWidth;
        blendedPreset.minClusterHeight = primary.minClusterHeight;
        blendedPreset.maxClusterHeight = primary.maxClusterHeight;
        blendedPreset.clusterFillPercent = primary.clusterFillPercent;
        blendedPreset.townLayoutChance = primary.townLayoutChance;
        blendedPreset.compactClusterFillMultiplier = primary.compactClusterFillMultiplier;
        blendedPreset.townRadius = primary.townRadius;
        blendedPreset.townHouseMultiplier = primary.townHouseMultiplier;
        blendedPreset.extraRouteCount = primary.extraRouteCount;
        blendedPreset.compactRouteFloorWidth = primary.compactRouteFloorWidth;
        blendedPreset.townRouteFloorWidth = primary.townRouteFloorWidth;
        blendedPreset.routeEdgeVariation = primary.routeEdgeVariation;
        blendedPreset.wildernessChance = primary.wildernessChance * primaryRatio + secondary.wildernessChance * secondaryRatio;
        blendedPreset.wildernessTreeMultiplier = primary.wildernessTreeMultiplier * primaryRatio + secondary.wildernessTreeMultiplier * secondaryRatio;
        blendedPreset.wildernessGrassPatchCountMultiplier = primary.wildernessGrassPatchCountMultiplier * primaryRatio + secondary.wildernessGrassPatchCountMultiplier * secondaryRatio;
        blendedPreset.wildernessGrassPatchSizeMultiplier = primary.wildernessGrassPatchSizeMultiplier * primaryRatio + secondary.wildernessGrassPatchSizeMultiplier * secondaryRatio;
        blendedPreset.wildernessClusterCountMultiplier = primary.wildernessClusterCountMultiplier * primaryRatio + secondary.wildernessClusterCountMultiplier * secondaryRatio;
        blendedPreset.wildernessClusterSizeMultiplier = primary.wildernessClusterSizeMultiplier * primaryRatio + secondary.wildernessClusterSizeMultiplier * secondaryRatio;

        blendedPreset.isShoreline = primary.isShoreline;
        blendedPreset.hasRiver = primary.hasRiver;
        blendedPreset.HousePrefabs = MergeWeighted(primary.HousePrefabs, secondary.HousePrefabs, primaryRatio, secondaryRatio);
        blendedPreset.FloorTiles = MergeWeighted(primary.FloorTiles, secondary.FloorTiles, primaryRatio, secondaryRatio);
        blendedPreset.WallTiles = MergeWeighted(primary.WallTiles, secondary.WallTiles, primaryRatio, secondaryRatio);
        blendedPreset.grassByFloor = MergeGrassByFloor(primary.grassByFloor, secondary.grassByFloor, primaryRatio, secondaryRatio);
        blendedPreset.TallGrass = MergeWeighted(primary.TallGrass, secondary.TallGrass, primaryRatio, secondaryRatio);
        blendedPreset.RoadMiddle = primary.RoadMiddle;
        blendedPreset.Sidewalk = primary.Sidewalk;
        blendedPreset.EastRoadTunnelEntrance = primary.EastRoadTunnelEntrance;
        blendedPreset.WestRoadTunnelEntrance = primary.WestRoadTunnelEntrance;
        blendedPreset.SouthRoadTunnelEntrance = primary.SouthRoadTunnelEntrance;
        blendedPreset.NorthRoadTunnelEntrance = primary.NorthRoadTunnelEntrance;
        blendedPreset.RoadTunnel = primary.RoadTunnel;
        blendedPreset.CrossRoad = primary.CrossRoad;
        blendedPreset.Path = primary.Path;
        blendedPreset.EnableNorthSouthRoads = primary.EnableNorthSouthRoads;
        blendedPreset.EnableEastWestRoads = primary.EnableEastWestRoads;
        blendedPreset.isGateTeleport = primary.isGateTeleport;
        blendedPreset.isNormalStreet = primary.isNormalStreet;
        blendedPreset.EnableSidewalks = primary.EnableSidewalks;
        blendedPreset.riverHorizontal = primary.riverHorizontal;
        blendedPreset.riverVertical = primary.riverVertical;
        blendedPreset.riverCorner = primary.riverCorner;
        blendedPreset.TransitionUp = primary.TransitionUp;
        blendedPreset.TransitionDown = primary.TransitionDown;
        blendedPreset.TransitionLeft = primary.TransitionLeft;
        blendedPreset.TransitionRight = primary.TransitionRight;
        blendedPreset.CornerNW = primary.CornerNW;
        blendedPreset.CornerNE = primary.CornerNE;
        blendedPreset.CornerSW = primary.CornerSW;
        blendedPreset.CornerSE = primary.CornerSE;
        blendedPreset.ObstacleTiles = MergeWeighted(primary.ObstacleTiles, secondary.ObstacleTiles, primaryRatio, secondaryRatio);
        blendedPreset.AnimatedObstacleTiles = MergeWeighted(primary.AnimatedObstacleTiles, secondary.AnimatedObstacleTiles, primaryRatio, secondaryRatio);
        blendedPreset.BackgroundItemTiles = MergeWeighted(primary.BackgroundItemTiles, secondary.BackgroundItemTiles, primaryRatio, secondaryRatio);
        blendedPreset.NPCPrefabs = MergeWeighted(primary.NPCPrefabs, secondary.NPCPrefabs, primaryRatio, secondaryRatio);
        blendedPreset.ItemPrefabs = MergeWeighted(primary.ItemPrefabs, secondary.ItemPrefabs, primaryRatio, secondaryRatio);
        blendedPreset.TreePrefabs = MergeWeighted(primary.TreePrefabs, secondary.TreePrefabs, primaryRatio, secondaryRatio);
        blendedPreset.MultipleItemObstaclePrefabs = MergeWeighted(primary.MultipleItemObstaclePrefabs, secondary.MultipleItemObstaclePrefabs, primaryRatio, secondaryRatio);
        blendedPreset.Tidepools = MergeWeighted(primary.Tidepools, secondary.Tidepools, primaryRatio, secondaryRatio);
        blendedPreset.Puddles = MergeWeighted(primary.Puddles, secondary.Puddles, primaryRatio, secondaryRatio);

        blendedPreset.NumberOfTrees = Mathf.RoundToInt(primary.NumberOfTrees * primaryRatio + secondary.NumberOfTrees * secondaryRatio);
        blendedPreset.NumberOfHouses = Mathf.RoundToInt(primary.NumberOfHouses * primaryRatio + secondary.NumberOfHouses * secondaryRatio);
        blendedPreset.NumberOfNPCs = Mathf.RoundToInt(primary.NumberOfNPCs * primaryRatio + secondary.NumberOfNPCs * secondaryRatio);
        blendedPreset.NumberOfObtainableItems = Mathf.RoundToInt(primary.NumberOfObtainableItems * primaryRatio + secondary.NumberOfObtainableItems * secondaryRatio);
        blendedPreset.NumberOfObstacles = Mathf.RoundToInt(primary.NumberOfObstacles * primaryRatio + secondary.NumberOfObstacles * secondaryRatio);
        blendedPreset.NumberOfAnimatedObstacles = Mathf.RoundToInt(primary.NumberOfAnimatedObstacles * primaryRatio + secondary.NumberOfAnimatedObstacles * secondaryRatio);
        blendedPreset.NumberOfMTObstacles = Mathf.RoundToInt(primary.NumberOfMTObstacles * primaryRatio + secondary.NumberOfMTObstacles * secondaryRatio);
        blendedPreset.NumberOfBackgroundItems = Mathf.RoundToInt(primary.NumberOfBackgroundItems * primaryRatio + secondary.NumberOfBackgroundItems * secondaryRatio);
        blendedPreset.grassPatchSize = Mathf.RoundToInt(primary.grassPatchSize * primaryRatio + secondary.grassPatchSize * secondaryRatio);
        blendedPreset.grassPatchCount = Mathf.RoundToInt(primary.grassPatchCount * primaryRatio + secondary.grassPatchCount * secondaryRatio);
        blendedPreset.tidepoolCount = Mathf.RoundToInt(primary.tidepoolCount * primaryRatio + secondary.tidepoolCount * secondaryRatio);
        blendedPreset.puddleCount = Mathf.RoundToInt(primary.puddleCount * primaryRatio + secondary.puddleCount * secondaryRatio);
        blendedPreset.videoForThisMap = primary.videoForThisMap != null ? primary.videoForThisMap : secondary.videoForThisMap;

        return blendedPreset;
    }

    private static List<WeightedItem<T>> MergeWeighted<T>(List<WeightedItem<T>> primary, List<WeightedItem<T>> secondary, float primaryRatio, float secondaryRatio)
    {
        var merged = new List<WeightedItem<T>>();

        if (primary != null && primary.Count > 0)
        {
            int totalPrimaryWeight = 0;
            foreach (var item in primary)
            {
                if (item != null)
                    totalPrimaryWeight += Mathf.Max(1, item.weight);
            }

            foreach (var item in primary)
            {
                if (item == null || item.item == null) continue;

                float ratioShare = totalPrimaryWeight > 0 ? (float)item.weight / totalPrimaryWeight : 0f;
                int blendedWeight = Mathf.Max(1, Mathf.RoundToInt(ratioShare * 100f * primaryRatio));

                merged.Add(new WeightedItem<T>
                {
                    item = item.item,
                    weight = blendedWeight
                });
            }
        }

        if (secondary != null && secondary.Count > 0)
        {
            int totalSecondaryWeight = 0;
            foreach (var item in secondary)
            {
                if (item != null)
                    totalSecondaryWeight += Mathf.Max(1, item.weight);
            }

            foreach (var item in secondary)
            {
                if (item == null || item.item == null) continue;

                float ratioShare = totalSecondaryWeight > 0 ? (float)item.weight / totalSecondaryWeight : 0f;
                int blendedWeight = Mathf.Max(1, Mathf.RoundToInt(ratioShare * 100f * secondaryRatio));

                merged.Add(new WeightedItem<T>
                {
                    item = item.item,
                    weight = blendedWeight
                });
            }
        }

        return merged;
    }

    private static List<GrassByFloor> MergeGrassByFloor(List<GrassByFloor> primary, List<GrassByFloor> secondary, float primaryRatio, float secondaryRatio)
    {
        var merged = new List<GrassByFloor>();

        if (primary != null)
        {
            foreach (var item in primary)
            {
                if (item == null) continue;
                var copy = new GrassByFloor
                {
                    floorTile = item.floorTile,
                    grassTile = new List<WeightedItem<TileBase>>()
                };

                if (item.grassTile != null && item.grassTile.Count > 0)
                {
                    int totalPrimaryGrassWeight = 0;
                    foreach (var grass in item.grassTile)
                    {
                        if (grass != null)
                            totalPrimaryGrassWeight += Mathf.Max(1, grass.weight);
                    }

                    foreach (var grass in item.grassTile)
                    {
                        if (grass == null || grass.item == null) continue;
                        float ratioShare = totalPrimaryGrassWeight > 0 ? (float)grass.weight / totalPrimaryGrassWeight : 0f;
                        int blendedWeight = Mathf.Max(1, Mathf.RoundToInt(ratioShare * 100f * primaryRatio));
                        copy.grassTile.Add(new WeightedItem<TileBase>
                        {
                            item = grass.item,
                            weight = blendedWeight
                        });
                    }
                }

                merged.Add(copy);
            }
        }

        if (secondary != null)
        {
            foreach (var item in secondary)
            {
                if (item == null) continue;
                var copy = new GrassByFloor
                {
                    floorTile = item.floorTile,
                    grassTile = new List<WeightedItem<TileBase>>()
                };

                if (item.grassTile != null && item.grassTile.Count > 0)
                {
                    int totalSecondaryGrassWeight = 0;
                    foreach (var grass in item.grassTile)
                    {
                        if (grass != null)
                            totalSecondaryGrassWeight += Mathf.Max(1, grass.weight);
                    }

                    foreach (var grass in item.grassTile)
                    {
                        if (grass == null || grass.item == null) continue;
                        float ratioShare = totalSecondaryGrassWeight > 0 ? (float)grass.weight / totalSecondaryGrassWeight : 0f;
                        int blendedWeight = Mathf.Max(1, Mathf.RoundToInt(ratioShare * 100f * secondaryRatio));
                        copy.grassTile.Add(new WeightedItem<TileBase>
                        {
                            item = grass.item,
                            weight = blendedWeight
                        });
                    }
                }

                merged.Add(copy);
            }
        }

        return merged;
    }
    public void ClearMap()
    {
        tunnelTeleportPoints.Clear();
        DestroySpawnedNPCs();

        // Clear tiles
        floorTileMap?.ClearAllTiles();
        tallGrassTileMap?.ClearAllTiles();
        wallTileMap?.ClearAllTiles();
        roofTileMap?.ClearAllTiles();
        itemsTileMap?.ClearAllTiles();
        solidObjectsTileMap?.ClearAllTiles();
        doorTileMap?.ClearAllTiles();
        roadTileMap?.ClearAllTiles();
        mapWallTileMap?.ClearAllTiles();
        pathTileMap?.ClearAllTiles();
        backgroundItemsMap?.ClearAllTiles();
        roadTunnelEntranceMap?.ClearAllTiles();
        leafTileMap?.ClearAllTiles();
        rootTileMap?.ClearAllTiles();
        nonCollisionLowTileMap?.ClearAllTiles();
        nonCollisionHighTileMap?.ClearAllTiles();
        nonCollisionLowTileMap2?.ClearAllTiles();
        riverTileMap?.ClearAllTiles();

        // Clear spawned GameObjects ONLY
        for (int i = spawnedObjectsRoot.childCount - 1; i >= 0; i--)
        {
            Destroy(spawnedObjectsRoot.GetChild(i).gameObject);
        }

        savedTileData.Clear();
        TileCount = 0;

        // IMPORTANT: actually reset grid instead of nulling it
        ResetGrid();

        Walkers = new List<WalkerObject>();
    }
    void ResetGrid()
    {
        gridHandler = new Grid[MapWidth, MapHeight];

        for (int x = 0; x < MapWidth; x++)
        {
            for (int y = 0; y < MapHeight; y++)
            {
                gridHandler[x, y] = Grid.EMPTY;
            }
        }
    }

    void InitializeGrid()
    {

        gridHandler = new Grid[MapWidth, MapHeight];

        for (int x = 0; x < MapWidth; x++)
        {
            for (int y = 0; y < MapHeight; y++)
            {
                gridHandler[x, y] = Grid.EMPTY;
            }
        }

        Walkers = new List<WalkerObject>();
        float effectiveWildernessChance = Mathf.Clamp01(wildernessChance);
        isWildernessMap = effectiveWildernessChance >= 1f
            || (effectiveWildernessChance > 0f && Random.value < effectiveWildernessChance);
        useTownLayout = !isWildernessMap && MapWidth >= 40 && MapHeight >= 40 && Random.value < townLayoutChance;
        townFloorCells.Clear();
        if (!useTownLayout)
            clusterFillPercent *= compactClusterFillMultiplier;
        
        GenerateClusters();
        if (hasRiver)
        {
            GenerateRiver();
        }
        GenerateTunnelsFromEntry(lastEntryDirection);
        
        

    }
    void SaveTile(string layerName, Vector3Int pos, TileBase tile)
    {
        if (tile == null) return;

        TileSaveData data = new TileSaveData
        {
            layerName = layerName,
            position = new Vector2Int(pos.x, pos.y),
            tileName = tile.name
        };

        savedTileData.Add(data);
    }

    Vector2 GetDirection()
    {
        int choice = Mathf.FloorToInt(Random.value * 4);
        switch (choice)
        {
            case 0: return Vector2.down;
            case 1: return Vector2.left;
            case 2: return Vector2.up;
            case 3: return Vector2.right;
            default: return Vector2.zero;
        }
    }
    class WalkerCluster
    {
        public RectInt bounds;
        public Vector2Int center;
    }
    void GenerateClusters()
    {
        int clusterCountMin = minClusters;
        int clusterCountMax = maxClusters;
        int clusterWidthMin = minClusterWidth;
        int clusterWidthMax = maxClusterWidth;
        int clusterHeightMin = minClusterHeight;
        int clusterHeightMax = maxClusterHeight;

        if (isWildernessMap)
        {
            float countMultiplier = Mathf.Max(0.1f, wildernessClusterCountMultiplier);
            float sizeMultiplier = Mathf.Clamp(wildernessClusterSizeMultiplier, 0.25f, 1f);
            clusterCountMin = Mathf.Max(1, Mathf.RoundToInt(minClusters * countMultiplier));
            clusterCountMax = Mathf.Max(clusterCountMin, Mathf.RoundToInt(maxClusters * countMultiplier));

            int maxWidthExclusive = Mathf.Max(5, MapWidth - 4);
            int maxHeightExclusive = Mathf.Max(5, MapHeight - 4);
            clusterWidthMin = Mathf.Clamp(Mathf.RoundToInt(minClusterWidth * sizeMultiplier), 4, maxWidthExclusive - 1);
            clusterWidthMax = Mathf.Clamp(Mathf.RoundToInt(maxClusterWidth * sizeMultiplier), clusterWidthMin + 1, maxWidthExclusive);
            clusterHeightMin = Mathf.Clamp(Mathf.RoundToInt(minClusterHeight * sizeMultiplier), 4, maxHeightExclusive - 1);
            clusterHeightMax = Mathf.Clamp(Mathf.RoundToInt(maxClusterHeight * sizeMultiplier), clusterHeightMin + 1, maxHeightExclusive);
        }

        int clusterCount = Random.Range(clusterCountMin, clusterCountMax + 1);
        List<WalkerCluster> clusters = new List<WalkerCluster>();

        for (int i = 0; i < clusterCount; i++)
        {
            int width = Random.Range(clusterWidthMin, clusterWidthMax);
            int height = Random.Range(clusterHeightMin, clusterHeightMax);

            int x = Random.Range(2, MapWidth - width - 2);
            int y = Random.Range(2, MapHeight - height - 2);

            RectInt bounds = new RectInt(x, y, width, height);
            Vector2Int center = new Vector2Int(x + width / 2, y + height / 2);

            clusters.Add(new WalkerCluster
            {
                bounds = bounds,
                center = center
            });

            RunWalkerCluster(bounds, center);
        }

        ConnectClusters(clusters);
        this.clusters = clusters;
    }
    void RunWalkerCluster(RectInt bounds, Vector2Int startPos)
    {
        Walkers.Clear();
        TileCount = 0;

        WalkerObject walker = new WalkerObject(startPos, GetDirection(), 0.5f);
        Walkers.Add(walker);

        int maxTiles = Mathf.FloorToInt(bounds.width * bounds.height * clusterFillPercent);

        int safety = 0;
        int maxIterations = 50000;

        while (TileCount < maxTiles && safety < maxIterations)
        {
            safety++;

           
            if (Walkers.Count == 0)
            {
                Debug.LogWarning("All walkers removed. Breaking.");
                break;
            }

            foreach (WalkerObject curWalker in Walkers)
            {
                Vector3Int pos = new Vector3Int(
                    Mathf.RoundToInt(curWalker.Position.x),
                    Mathf.RoundToInt(curWalker.Position.y),
                    0
                );

                if (!bounds.Contains(new Vector2Int(pos.x, pos.y)))
                    continue;

                if (gridHandler[pos.x, pos.y] != Grid.FLOOR)
                {
                    Tile floor = WeightedRandom.Pick(floorTiles);
                    floorTileMap.SetTile(pos, floor);
                    gridHandler[pos.x, pos.y] = Grid.FLOOR;
                    SaveTile("floorTileMap", pos, floor);
                    TileCount++;
                }
            }

            ChanceToRemove();
            ChanceToRedirect();
            ChanceToCreate();
            UpdatePositionWithinBounds(bounds);
        }

        if (safety >= maxIterations)
        {
            Debug.LogWarning("Cluster generation hit safety limit.");
        }
    }
    void UpdatePositionWithinBounds(RectInt bounds)
    {
        for (int i = 0; i < Walkers.Count; i++)
        {
            WalkerObject w = Walkers[i];
            w.Position += w.Direction;

            w.Position.x = Mathf.Clamp(w.Position.x, bounds.xMin + 1, bounds.xMax - 2);
            w.Position.y = Mathf.Clamp(w.Position.y, bounds.yMin + 1, bounds.yMax - 2);

            Walkers[i] = w;
        }
    }
    void ConnectClusters(List<WalkerCluster> clusters)
    {
        for (int i = 0; i < clusters.Count - 1; i++)
        {
            Vector2Int a = clusters[i].center;
            Vector2Int b = clusters[i + 1].center;

            CarveCorridor(a, b);
        }
    }
    void CarveCorridor(Vector2Int start, Vector2Int end)
    {
        Vector2Int pos = start;

        while (pos.x != end.x)
        {
            pos.x += (end.x > pos.x) ? 1 : -1;
            CarveTile(pos);
        }

        while (pos.y != end.y)
        {
            pos.y += (end.y > pos.y) ? 1 : -1;
            CarveTile(pos);
        }
    }
    void CarveTile(Vector2Int pos)
    {
        if (gridHandler[pos.x, pos.y] == Grid.EMPTY)
        {
            Tile floor = WeightedRandom.Pick(floorTiles);
            floorTileMap.SetTile(new Vector3Int(pos.x, pos.y, 0), floor);
            gridHandler[pos.x, pos.y] = Grid.FLOOR;
            SaveTile("floorTileMap", new Vector3Int(pos.x, pos.y, 0), floor);
        }
    }
    IEnumerator CreateFloors()
    {
        while ((float)TileCount / (float)gridHandler.Length < FillPercentage)
        {
            bool hasCreatedFloor = false;
            foreach (WalkerObject curWalker in Walkers)
            {
                Vector3Int curPos = new Vector3Int((int)curWalker.Position.x, (int)curWalker.Position.y, 0);

                if (gridHandler[curPos.x, curPos.y] != Grid.FLOOR)
                {
                    
                    Tile randomFloor = WeightedRandom.Pick(floorTiles);

                    floorTileMap.SetTile(curPos, randomFloor);
                    TileCount++;
                    gridHandler[curPos.x, curPos.y] = Grid.FLOOR;
                    SaveTile("floorTileMap", curPos, randomFloor);
                    hasCreatedFloor = true;
                }
            }

            ChanceToRemove();
            ChanceToRedirect();
            ChanceToCreate();
            UpdatePosition();

            if (hasCreatedFloor)
            {
                yield return new WaitForSeconds(WaitTime);
            }
        }
        if (isNormalStreet) 
        { 
            GenerateRoads(); 
        }
        else
        {
            GenerateTunnelsFromEntry(lastEntryDirection);
        }
    }

    void ChanceToRemove()
    {
        int updatedCount = Walkers.Count;
        for (int i = 0; i < updatedCount; i++)
        {
            if (Random.value < Walkers[i].ChanceToChange && Walkers.Count > 1)
            {
                Walkers.RemoveAt(i);
                break;
            }
        }
    }

    void ChanceToRedirect()
    {
        for (int i = 0; i < Walkers.Count; i++)
        {
            if (Random.value < Walkers[i].ChanceToChange)
            {
                WalkerObject curWalker = Walkers[i];
                curWalker.Direction = GetDirection();
                Walkers[i] = curWalker;
            }
        }
    }

    void ChanceToCreate()
    {
        int updatedCount = Walkers.Count;
        for (int i = 0; i < updatedCount; i++)
        {
            if (Random.value < Walkers[i].ChanceToChange && Walkers.Count < MaximumWalkers)
            {
                Vector2 newDirection = GetDirection();
                Vector2 newPosition = Walkers[i].Position;

                WalkerObject newWalker = new WalkerObject(newPosition, newDirection, 0.5f);
                Walkers.Add(newWalker);
            }
        }
    }

    void UpdatePosition()
    {
        for (int i = 0; i < Walkers.Count; i++)
        {
            WalkerObject foundWalker = Walkers[i];
            foundWalker.Position += foundWalker.Direction;
            foundWalker.Position.x = Mathf.Clamp(foundWalker.Position.x, 1, MapWidth - 2);
            foundWalker.Position.y = Mathf.Clamp(foundWalker.Position.y, 1, MapHeight - 2);
            Walkers[i] = foundWalker;
        }
    }

    void CreateWalls()
    {
        for (int x = 0; x < MapWidth; x++)
        {
            for (int y = 0; y < MapHeight ; y++)
            {
                if (gridHandler[x, y] == Grid.EMPTY)
                {
                    Tile randomFloor = WeightedRandom.Pick(floorTiles);
                    Tile randomWall = WeightedRandom.Pick(wallTiles);

                    Vector3Int pos = new Vector3Int(x, y, 0);
                    mapWallTileMap.SetTile(pos, randomWall);
                    floorTileMap.SetTile(pos, randomFloor);
                    SaveTile("floorTileMap", pos, randomFloor);
                    gridHandler[x, y] = Grid.WALL;
                    SaveTile("mapWallTileMap", pos, randomWall);
                }
            }
        }

        CreateOuterWallBorder();

        // Once walls are generated, generate other features
        PlaceHouses();
        GenerateGrassPatches();
        
    }

    private void CreateOuterWallBorder()
    {
        const int borderThickness = 5;
        if (MapWidth <= borderThickness * 2 || MapHeight <= borderThickness * 2)
            return;

        for (int x = 0; x < MapWidth; x++)
        {
            for (int y = 0; y < MapHeight; y++)
            {
                bool isOuterBorder = x < borderThickness || x >= MapWidth - borderThickness
                    || y < borderThickness || y >= MapHeight - borderThickness;
                Grid cell = gridHandler[x, y];
                if (!isOuterBorder || cell == Grid.TUNNEL || cell == Grid.ROAD || cell == Grid.SIDEWALK)
                    continue;

                Vector3Int pos = new Vector3Int(x, y, 0);
                Tile floor = WeightedRandom.Pick(floorTiles);
                Tile wall = WeightedRandom.Pick(wallTiles);

                roadTileMap?.SetTile(pos, null);
                pathTileMap?.SetTile(pos, null);
                riverTileMap?.SetTile(pos, null);
                riverTileMap?.SetTransformMatrix(pos, Matrix4x4.identity);
                floorTileMap?.SetTile(pos, floor);
                mapWallTileMap?.SetTile(pos, wall);
                gridHandler[x, y] = Grid.WALL;

                SaveTile("floorTileMap", pos, floor);
                SaveTile("mapWallTileMap", pos, wall);
            }
        }
    }
    List<Vector2Int> riverTiles = new List<Vector2Int>();
    void GenerateRiver()
    {
        riverTiles.Clear();

        Vector2Int start = new Vector2Int(0, Random.Range(5, MapHeight - 5));
        Vector2Int end = new Vector2Int(MapWidth - 1, Random.Range(5, MapHeight - 5));

        Vector2Int current = start;
        Vector2Int dir = Vector2Int.right;

        int safety = MapWidth * MapHeight;

        int verticalRun = 0;

        while (current != end && safety-- > 0)
        {
            riverTiles.Add(current);

            int dx = end.x - current.x;
            int dy = end.y - current.y;

            float r = Random.value;

            // Mostly continue right
            if (r < 0.65f)
            {
                dir = Vector2Int.right;
                verticalRun = 0;
            }
            // Small upward bend
            else if (r < 0.82f && verticalRun < 3 && current.y < MapHeight - 3)
            {
                dir = Vector2Int.up;
                verticalRun++;
            }
            // Small downward bend
            else if (verticalRun < 3 && current.y > 3)
            {
                dir = Vector2Int.down;
                verticalRun++;
            }
            else
            {
                dir = Vector2Int.right;
                verticalRun = 0;
            }

            current += dir;

            if (!InBounds(current))
                break;
        }

        riverTiles.Add(end);

        BuildRiverTiles();
    }

    void BuildRiverTiles()
    {
        HashSet<Vector2Int> riverSet = new HashSet<Vector2Int>(riverTiles);

        foreach (Vector2Int pos in riverTiles)
        if (gridHandler[pos.x, pos.y] != Grid.ROAD)
        {
            bool up = riverSet.Contains(pos + Vector2Int.up);
            bool down = riverSet.Contains(pos + Vector2Int.down);
            bool left = riverSet.Contains(pos + Vector2Int.left);
            bool right = riverSet.Contains(pos + Vector2Int.right);

            TileBase tile = null;
            Matrix4x4 matrix = Matrix4x4.identity;

            // Straight
            if (up && down)
            {
                tile = riverVertical;
            }
            else if (left && right)
            {
                tile = riverHorizontal;
            }

            // Corners
            else if (down && right)
            {
                tile = riverCorner;
                matrix = Matrix4x4.Rotate(Quaternion.Euler(0, 0, 0));
            }
            else if (up && right)
            {
                tile = riverCorner;
                matrix = Matrix4x4.Rotate(Quaternion.Euler(0, 0, 90));
            }
            else if (up && left)
            {
                tile = riverCorner;
                matrix = Matrix4x4.Rotate(Quaternion.Euler(0, 0, 180));
            }
            else if (down && left)
            {
                tile = riverCorner;
                matrix = Matrix4x4.Rotate(Quaternion.Euler(0, 0, 270));
            }

            // Ends
            else if (up || down)
            {
                tile = riverVertical;
            }
            else if (left || right)
            {
                tile = riverHorizontal;
            }

            Vector3Int v3 = (Vector3Int)pos;

            Tile floor = WeightedRandom.Pick(floorTiles);
            floorTileMap.SetTile(v3, floor);
            SaveTile("floorTileMap", v3, floor);

            riverTileMap.SetTile(v3, tile);
            riverTileMap.SetTransformMatrix(v3, matrix);

            gridHandler[pos.x, pos.y] = Grid.RIVER;

            SaveTile(riverTileMap.name, v3, tile);
        }
    }
    bool InBounds(Vector2Int pos)
    {
        return pos.x >= 0 && pos.x < MapWidth && pos.y >= 0 && pos.y < MapHeight;
    }
    Vector2Int NormalizeDirection(Vector2Int dir)
    {
        if (Mathf.Abs(dir.x) > Mathf.Abs(dir.y))
            return new Vector2Int(Mathf.Sign(dir.x) > 0 ? 1 : -1, 0);

        if (Mathf.Abs(dir.y) > Mathf.Abs(dir.x))
            return new Vector2Int(0, Mathf.Sign(dir.y) > 0 ? 1 : -1);

        // fallback: treat (0,0) as down
        return Vector2Int.down;
    }
    Vector2Int GetRandomPositionForDirection(Vector2Int dir)
    {
        int minX = MapWidth / 4;
        int maxX = MapWidth - MapWidth / 4;
        int minY, maxY;

        if (dir == Vector2Int.up)
        {
            minY = MapHeight * 3 / 4;
            maxY = MapHeight - 5;
        }
        else if (dir == Vector2Int.down)
        {
            minY = 5;
            maxY = MapHeight / 4;
        }
        else if (dir == Vector2Int.left)
        {
            minX = 5;
            maxX = MapWidth / 4;
            minY = MapHeight / 4;
            maxY = MapHeight * 3 / 4;
        }
        else // right
        {
            minX = MapWidth * 3 / 4;
            maxX = MapWidth - 5;
            minY = MapHeight / 4;
            maxY = MapHeight * 3 / 4;
        }

        Vector2Int pos;
        int safety = 1000;
        do
        {
            pos = new Vector2Int(Random.Range(minX, maxX), Random.Range(minY, maxY));
            safety--;
        } while (!InBounds(pos) || gridHandler[pos.x, pos.y] != Grid.EMPTY && safety > 0);

        return pos;
    }
    Vector2Int GetFixedGatePositionForDirection(Vector2Int dir)
    {
        int midY = MapHeight / 2;
        int midX = MapWidth / 2;

        if (dir == Vector2Int.left)
            return new Vector2Int(4, midY);
        if (dir == Vector2Int.right)
            return new Vector2Int(MapWidth - 5, midY);
        if (dir == Vector2Int.up)
            return new Vector2Int(midX, MapHeight - 5);
        if (dir == Vector2Int.down)
            return new Vector2Int(midX, 4);

        return new Vector2Int(midX, midY);
    }
    void GenerateTunnelsFromEntry(Vector2Int entryDirRaw)
    {
        if (isShoreline)
        {
            GenerateShorelineWestGates();
        }
        Vector2Int entryDir = NormalizeDirection(entryDirRaw);
        List<(Vector2Int pos, Vector2Int dir)> tunnels = new();

        // Main exit (opposite side of where you came from)
        Vector2Int exitDir = -entryDir;
        Vector2Int mainExitPos = GetFixedGatePositionForDirection(exitDir);

        Vector2Int mainEntrance = PlaceGates(mainExitPos, exitDir);
        if (tunnelTeleportPoints.ContainsKey(mainExitPos))
        {
            tunnels.Add((mainEntrance, exitDir));
        }
        else
        {
            Debug.LogError($"Could not place the required tunnel gate at {mainExitPos} facing {exitDir}. Check the preset's entrance tile assignment.", this);
        }

        // Extra tunnels
        int extraCount = Random.Range(1, 4);

        List<Vector2Int> possibleDirs = new()
    {
        Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right
    };
        possibleDirs.Remove(exitDir);
        possibleDirs.Shuffle();

        for (int i = 0; i < extraCount && i < possibleDirs.Count; i++)
        {
            Vector2Int dir = possibleDirs[i];
            Vector2Int pos = GetRandomPositionForDirection(dir);

            Vector2Int extraEntrance = PlaceGates(pos, dir);
            if (tunnelTeleportPoints.ContainsKey(pos))
                tunnels.Add((extraEntrance, dir));
        }

        // Now roads will use correct entrance positions
        if (tunnels.Count == 0)
        {
            CreateWalls();
            return;
        }

        GenerateConnectingRoads(tunnels);
        foreach (var tunnel in tunnels)
        {
            Vector2Int entrance = tunnel.pos + tunnel.dir * 2;
            TileBase entranceTile = GetDirectionalTunnelEntranceTile(tunnel.dir);
            if (isShoreline && entranceTile == WestRoadTunnelEntrance)
                continue;

            PlaceGateBorder(entrance, tunnel.dir);
        }
    }
    void GenerateShorelineWestGates()
    {
        Vector2Int dir = Vector2Int.left;

        for (int x = 0; x <= 6; x++)
        {
            for (int y = 0; y < MapHeight; y++)
            {
                Vector2Int gatePos = new Vector2Int(x, y);

                // Don't overwrite walls or existing tunnels
                if (gridHandler[x, y] == Grid.WALL || gridHandler[x, y] == Grid.TUNNEL)
                    continue;

                PlaceShorelineGate(gatePos, dir);
            }
        }
    }
    void PlaceShorelineGate(Vector2Int entrance, Vector2Int dir)
    {
        if (WestRoadTunnelEntrance == null)
        {
            Debug.LogError("Cannot place shoreline gates because the west entrance tile is not assigned.", this);
            return;
        }

        Vector3Int pos = (Vector3Int)entrance;

        // Floor underneath
        Tile floor = WeightedRandom.Pick(floorTiles);
        floorTileMap.SetTile(pos, floor);
        SaveTile("floorTileMap", pos, floor);

        // Gate tile
        roadTunnelEntranceMap.SetTile(pos, WestRoadTunnelEntrance);
        SaveTile(roadTunnelEntranceMap.name, pos, WestRoadTunnelEntrance);

        Matrix4x4 matrix = Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, 180f));
        roadTunnelEntranceMap.SetTransformMatrix(pos, matrix);

        gridHandler[entrance.x, entrance.y] = Grid.TUNNEL;

        // Teleport data
        TunnelTeleportData teleportData = CreateRuntimeTeleportData(entrance, dir, WestRoadTunnelEntrance);
        if (teleportData != null)
            tunnelTeleportPoints[entrance] = teleportData;

        // Small road going INTO the map
        Vector2Int roadStart = entrance + Vector2Int.right;
        if (pos.y > 10 && pos.y < MapHeight - 10)
        {
            for (int i = 0; i < 2; i++)
            {
                if (!InBounds(roadStart))
                    break;

                SetRoadTile(roadStart);
                roadStart += Vector2Int.right;
            }
        }
        
    }
    Vector2Int PlaceGates(Vector2Int gatePos, Vector2Int dir)
    {
        // gatePos IS the entrance tile
        Vector2Int entrance = gatePos;

        Vector3Int entrancePos = (Vector3Int)entrance;
        TileBase entranceTile = GetDirectionalTunnelEntranceTile(dir);

        if (entranceTile == null)
            return entrance;

        // 1. Place floor under the gate (IMPORTANT)
        Tile floor = WeightedRandom.Pick(floorTiles);
        floorTileMap.SetTile(entrancePos, floor);
        SaveTile("floorTileMap", entrancePos, floor);

        // 2. Now place the gate tile itself on the entrance tilemap
        if (isShoreline)
        {
            if (entranceTile != WestRoadTunnelEntrance)
            {
                roadTunnelEntranceMap.SetTile(entrancePos, entranceTile);
                gridHandler[entrance.x, entrance.y] = Grid.TUNNEL;
                SaveTile(roadTunnelEntranceMap.name, entrancePos, entranceTile);
            }
            else if (roadTunnelEntranceMap.GetTile(entrancePos) != entranceTile)
            {
                return entrance;
            }
        }
        else
        {
            roadTunnelEntranceMap.SetTile(entrancePos, entranceTile);
            gridHandler[entrance.x, entrance.y] = Grid.TUNNEL;
            SaveTile(roadTunnelEntranceMap.name, entrancePos, entranceTile);
        }

        // Teleport point keyed on the entrance tile the player stands on
        TunnelTeleportData teleportData = CreateRuntimeTeleportData(entrance, dir, entranceTile);
        if (teleportData == null)
            return entrance;
        tunnelTeleportPoints[entrance] = teleportData;

        

        // --- Road going INTO the map, behind the tunnel entrance ---

        // dir = which way the tunnel "points" (outwards).
        // So inside-the-map is the opposite: -dir.
        Vector2Int roadStart = entrance - dir * 2;
        SetRoadTile(entrance - dir);  
        Vector2Int roadEnd = entrance;              // end at the entrance
        Vector2Int current = roadStart;

        while (current != roadEnd)
        {
            SetRoadTile(current);
            current += dir; // step toward the entrance
        }

        return roadStart; // this is the true tunnel entrance position
    }

    private void PlaceGateBorder(Vector2Int entrance, Vector2Int outwardDirection)
    {
        if (wallTileMap == null)
            return;

        TileBase borderTile = GetGateBorderTile();
        if (borderTile == null)
            return;

        Vector2Int perpendicular = new Vector2Int(-outwardDirection.y, outwardDirection.x);
        PlaceGateBorderTile(entrance + outwardDirection, borderTile);
        PlaceGateBorderTile(entrance + perpendicular, borderTile);
        PlaceGateBorderTile(entrance - perpendicular, borderTile);
    }

    private TileBase GetGateBorderTile()
    {
        if (RoadTunnel != null)
            return RoadTunnel;

        if (wallTiles == null)
            return null;

        foreach (WeightedItem<Tile> wallTile in wallTiles)
        {
            if (wallTile != null && wallTile.item != null)
                return wallTile.item;
        }

        return null;
    }

    private void PlaceGateBorderTile(Vector2Int position, TileBase borderTile)
    {
        if (!InBounds(position) || borderTile == null)
            return;

        Grid cell = gridHandler[position.x, position.y];
        if (cell == Grid.ROAD || cell == Grid.SIDEWALK || cell == Grid.TUNNEL)
            return;

        Vector3Int tilePosition = new Vector3Int(position.x, position.y, 0);
        roadTileMap?.SetTile(tilePosition, null);
        pathTileMap?.SetTile(tilePosition, null);
        wallTileMap.SetTile(tilePosition, borderTile);
        gridHandler[position.x, position.y] = Grid.WALL;
        SaveTile(wallTileMap.name, tilePosition, borderTile);
    }

    private TunnelTeleportData CreateRuntimeTeleportData(Vector2Int entrance, Vector2Int dir, TileBase entranceTile)
    {
        TunnelTeleportData assetData = entranceTile is TeleportTile teleportTile ? teleportTile.teleportData : null;
        if (assetData == null)
        {
            Debug.LogError($"Tunnel tile at {entrance} is not a TeleportTile with teleport data; it cannot be used as a gate.", this);
            return null;
        }

        return new TunnelTeleportData
        {
            destination = assetData.destination,
            toProceduralMap = assetData.toProceduralMap,
            side = assetData.side,
            direction = dir,
            mapPreset = assetData.mapPreset != null
                ? new List<WeightedItem<MapPreset>>(assetData.mapPreset)
                : new List<WeightedItem<MapPreset>>()
        };
    }
    void GenerateOrganicPath(Vector2Int start, Vector2Int end)
    {
        Vector2Int current = start;
        int safety = MapWidth * MapHeight;
        int baseFloorWidth = useTownLayout ? townRouteFloorWidth : compactRouteFloorWidth;
        int minimumFloorWidth = Mathf.Max(1, baseFloorWidth - routeEdgeVariation);
        int maximumFloorWidth = baseFloorWidth + routeEdgeVariation;
        int leftFloorWidth = Random.Range(minimumFloorWidth, maximumFloorWidth + 1);
        int rightFloorWidth = Random.Range(minimumFloorWidth, maximumFloorWidth + 1);

        SetRoadTile(current);

        while (current != end && safety-- > 0)
        {
            int dx = end.x - current.x;
            int dy = end.y - current.y;

            Vector2Int step = Vector2Int.zero;

            // Decide whether to move horizontally or vertically this step.
            bool canMoveX = dx != 0;
            bool canMoveY = dy != 0;

            if (canMoveX && canMoveY)
            {
                // Randomly choose axis when both are possible
                if (Random.value < 0.5f)
                {
                    step = new Vector2Int(dx > 0 ? 1 : -1, 0);
                }
                else
                {
                    step = new Vector2Int(0, dy > 0 ? 1 : -1);
                }
            }
            else if (canMoveX)
            {
                step = new Vector2Int(dx > 0 ? 1 : -1, 0);
            }
            else if (canMoveY)
            {
                step = new Vector2Int(0, dy > 0 ? 1 : -1);
            }
            else
            {
                // Already at end (shouldn't really hit this because of loop condition)
                break;
            }

            Vector2Int next = current + step;

            if (!InBounds(next))
            {
                // If somehow out of bounds, bail to avoid infinite loop
                break;
            }

            current = next;
            SetRoadTile(current);

            // Keep the road tile itself one cell wide; carve a variable floor valley around it.
            leftFloorWidth = VaryRouteEdgeWidth(leftFloorWidth, minimumFloorWidth, maximumFloorWidth);
            rightFloorWidth = VaryRouteEdgeWidth(rightFloorWidth, minimumFloorWidth, maximumFloorWidth);
            Vector2Int perpendicular = new Vector2Int(-step.y, step.x);
            CarveRouteFloorShoulder(current, perpendicular, leftFloorWidth, rightFloorWidth);
        }

        // The randomized path is monotonic, but retain a deterministic fallback in case
        // future route rules introduce a blocked step or the safety bound is reached.
        while (current != end)
        {
            if (current.x != end.x)
                current.x += end.x > current.x ? 1 : -1;
            else
                current.y += end.y > current.y ? 1 : -1;

            SetRoadTile(current);
            Vector2Int fallbackPerpendicular = Mathf.Abs(end.x - current.x) > Mathf.Abs(end.y - current.y)
                ? Vector2Int.up
                : Vector2Int.right;
            CarveRouteFloorShoulder(current, fallbackPerpendicular, leftFloorWidth, rightFloorWidth);
        }
    }

    private int VaryRouteEdgeWidth(int currentWidth, int minimumWidth, int maximumWidth)
    {
        // Most steps retain the current bank width; occasional small changes create natural bends.
        if (Random.value < 0.28f)
            currentWidth += Random.Range(-1, 2);

        return Mathf.Clamp(currentWidth, minimumWidth, maximumWidth);
    }

    private void CarveRouteFloorShoulder(Vector2Int roadPosition, Vector2Int perpendicular, int leftWidth, int rightWidth)
    {
        for (int distance = 1; distance <= leftWidth; distance++)
            CarveWalkableFloor(roadPosition + perpendicular * distance);

        for (int distance = 1; distance <= rightWidth; distance++)
            CarveWalkableFloor(roadPosition - perpendicular * distance);
    }

    private void CarveWalkableFloor(Vector2Int position)
    {
        if (!InBounds(position))
            return;

        Grid cell = gridHandler[position.x, position.y];
        if (cell != Grid.EMPTY && cell != Grid.FLOOR && cell != Grid.WALL)
            return;

        Vector3Int tilePosition = new Vector3Int(position.x, position.y, 0);
        if (cell == Grid.WALL)
        {
            mapWallTileMap?.SetTile(tilePosition, null);
            wallTileMap?.SetTile(tilePosition, null);
        }

        Tile floor = WeightedRandom.Pick(floorTiles);
        floorTileMap.SetTile(tilePosition, floor);
        gridHandler[position.x, position.y] = Grid.FLOOR;
        SaveTile("floorTileMap", tilePosition, floor);
    }

    void GenerateConnectingRoads(List<(Vector2Int pos, Vector2Int dir)> tunnels)
    {
        if (tunnels == null || tunnels.Count == 0)
            return;

        if (useTownLayout)
        {
            int margin = Mathf.CeilToInt(GetTownDistrictRadius() * 1.2f) + 3;
            townCenter = new Vector2Int(
                Mathf.Clamp(MapWidth / 2 + Random.Range(-MapWidth / 10, MapWidth / 10 + 1), margin, MapWidth - margin - 1),
                Mathf.Clamp(MapHeight / 2 + Random.Range(-MapHeight / 10, MapHeight / 10 + 1), margin, MapHeight - margin - 1));
            CarveTownDistrict(townCenter);
        }

        // Town layouts route through their plaza; compact layouts use a variable cluster hub.
        Vector2Int hub;
        if (useTownLayout)
        {
            hub = townCenter;
        }
        else if (this.clusters != null && this.clusters.Count > 0)
        {
            int randomIndex = Random.Range(0, this.clusters.Count);
            hub = this.clusters[randomIndex].center;
        }
        else
        {
            // fallback to average
            Vector2 sum = Vector2.zero;
            foreach (var t in tunnels)
            {
                sum += (Vector2)t.pos;
            }
            Vector2 average = sum / tunnels.Count;
            hub = new Vector2Int(
                Mathf.RoundToInt(average.x),
                Mathf.RoundToInt(average.y)
            );
        }

        // Clamp hub so it's safely inside the map
        hub.x = Mathf.Clamp(hub.x, 2, MapWidth - 3);
        hub.y = Mathf.Clamp(hub.y, 2, MapHeight - 3);

        // Make sure the hub itself is a road tile
        SetRoadTile(hub);

        // --- Connect each tunnel entrance to the hub with a clean path ---
        foreach (var t in tunnels)
        {
            GenerateOrganicPath(t.pos, hub);
        }

        // Optional links add loops/branches on town layouts; compact maps stay route-focused.
        int routeCount = useTownLayout ? extraRouteCount : Mathf.Min(1, extraRouteCount);
        if (this.clusters != null && this.clusters.Count > 1)
        {
            for (int i = 0; i < routeCount; i++)
            {
                WalkerCluster cluster = this.clusters[Random.Range(0, this.clusters.Count)];
                GenerateOrganicPath(cluster.center, hub);
            }
        }

        CreateWalls();
    }

    private void CarveTownDistrict(Vector2Int center)
    {
        float radius = GetTownDistrictRadius();
        float radiusX = radius * Random.Range(0.9f, 1.2f);
        float radiusY = radius * Random.Range(0.75f, 1.15f);
        int shape = Random.Range(0, 3);
        float rotation = Random.Range(0f, 360f) * Mathf.Deg2Rad;
        float phaseA = Random.Range(0f, Mathf.PI * 2f);
        float phaseB = Random.Range(0f, Mathf.PI * 2f);
        float phaseC = Random.Range(0f, Mathf.PI * 2f);
        int minX = Mathf.Max(2, center.x - Mathf.CeilToInt(radiusX));
        int maxX = Mathf.Min(MapWidth - 3, center.x + Mathf.CeilToInt(radiusX));
        int minY = Mathf.Max(2, center.y - Mathf.CeilToInt(radiusY));
        int maxY = Mathf.Min(MapHeight - 3, center.y + Mathf.CeilToInt(radiusY));

        for (int x = minX; x <= maxX; x++)
        {
            for (int y = minY; y <= maxY; y++)
            {
                float offsetX = x - center.x;
                float offsetY = y - center.y;
                float localX = (offsetX * Mathf.Cos(rotation) + offsetY * Mathf.Sin(rotation)) / radiusX;
                float localY = (-offsetX * Mathf.Sin(rotation) + offsetY * Mathf.Cos(rotation)) / radiusY;
                if (!IsInsideTownShape(localX, localY, shape, phaseA, phaseB, phaseC))
                    continue;

                Vector2Int cell = new Vector2Int(x, y);
                if (gridHandler[x, y] == Grid.EMPTY)
                    CarveTile(cell);
                if (gridHandler[x, y] == Grid.FLOOR)
                    townFloorCells.Add(cell);
            }
        }
    }

    private bool IsInsideTownShape(float x, float y, int shape, float phaseA, float phaseB, float phaseC)
    {
        if (shape == 1)
        {
            // A rounded L formed from two joined arms, with subtly wandering edges.
            float edgeNoise = 0.035f * Mathf.Sin(x * 9f + phaseA) + 0.025f * Mathf.Sin(y * 7f + phaseB);
            bool longArm = IsInsideRoundedRectangle(x, y, -0.96f, 0.38f, -0.34f - edgeNoise, 0.34f + edgeNoise, 0.16f);
            bool shortArm = IsInsideRoundedRectangle(x, y, -0.32f - edgeNoise, 0.34f + edgeNoise, -0.34f, 0.96f, 0.16f);
            return longArm || shortArm;
        }

        float angle = Mathf.Atan2(y, x);
        float radius = Mathf.Sqrt(x * x + y * y);
        float boundary = 1f
            + 0.09f * Mathf.Sin(angle * 3f + phaseA)
            + 0.055f * Mathf.Sin(angle * 5f + phaseB)
            + 0.035f * Mathf.Sin(angle * 8f + phaseC);

        if (shape == 0)
        {
            // An oval with mild low-frequency asymmetry rather than a perfect ellipse.
            float ellipseRadius = Mathf.Sqrt(x * x + y * y);
            float ovalEdge = 1f + 0.045f * Mathf.Sin(angle * 2f + phaseA) + 0.025f * Mathf.Sin(angle * 6f + phaseC);
            return ellipseRadius <= ovalEdge;
        }

        // A broad, naturally lobed town footprint with no high-frequency per-cell noise.
        return radius <= boundary;
    }

    private static bool IsInsideRoundedRectangle(float x, float y, float minX, float maxX, float minY, float maxY, float cornerRadius)
    {
        float centerX = (minX + maxX) * 0.5f;
        float centerY = (minY + maxY) * 0.5f;
        float halfWidth = (maxX - minX) * 0.5f - cornerRadius;
        float halfHeight = (maxY - minY) * 0.5f - cornerRadius;
        float outsideX = Mathf.Max(Mathf.Abs(x - centerX) - halfWidth, 0f);
        float outsideY = Mathf.Max(Mathf.Abs(y - centerY) - halfHeight, 0f);
        return outsideX * outsideX + outsideY * outsideY <= cornerRadius * cornerRadius;
    }

    private float GetTownDistrictRadius()
    {
        float maximumRadius = Mathf.Max(8f, (Mathf.Min(MapWidth, MapHeight) - 10f) / 2.4f);
        return Mathf.Clamp(townRadius, 8f, maximumRadius);
    }

    void SetRoadTile(Vector2Int pos)
    {
        if (!InBounds(pos))
            return;

        // Preserve gate visuals/data, but cut a continuous route through generated walls
        // and rivers instead of silently omitting those route cells.
        if (gridHandler[pos.x, pos.y] == Grid.TUNNEL)
            return;

        Vector3Int v3 = (Vector3Int)pos;
        if (gridHandler[pos.x, pos.y] == Grid.WALL)
        {
            mapWallTileMap?.SetTile(v3, null);
            wallTileMap?.SetTile(v3, null);
            Tile floor = WeightedRandom.Pick(floorTiles);
            floorTileMap?.SetTile(v3, floor);
            SaveTile("floorTileMap", v3, floor);
        }
        if (gridHandler[pos.x, pos.y] == Grid.RIVER)
        {
            riverTileMap?.SetTile(v3, null);
            riverTileMap?.SetTransformMatrix(v3, Matrix4x4.identity);
        }

        roadTileMap.SetTile(v3, RoadMiddleTile);
        gridHandler[pos.x, pos.y] = Grid.ROAD;

        SaveTile(roadTileMap.name, v3, RoadMiddleTile);
    }
    void GenerateRoads()
    {
        Vector2Int center = new Vector2Int(MapWidth / 2, MapHeight / 2);
        int roadLength = Mathf.Min(MapWidth, MapHeight) / 2 - SidewalkWidth - 2;

        Dictionary<Vector2Int, string> directions = new Dictionary<Vector2Int, string>();
        if (EnableNorthSouthRoads)
        {
            directions.Add(Vector2Int.up, "Up");
            directions.Add(Vector2Int.down, "Down");
        }
        if (EnableEastWestRoads)
        {
            directions.Add(Vector2Int.left, "Left");
            directions.Add(Vector2Int.right, "Right");
        }

        List<(Vector2Int endPos, Vector2Int dir)> roadEnds = new(); // Store ends for tunnel placement

        foreach (var kvp in directions)
        {
            Vector2Int dir = kvp.Key;
            Vector2Int perp = new Vector2Int(-dir.y, dir.x);

            for (int i = 0; i < roadLength; i++)
            {
                Vector2Int basePos = center + dir * i;

                // Center road strip
                for (int w = -RoadWidth / 2; w <= RoadWidth / 2; w++)
                {
                    Vector2Int roadPos = basePos + perp * w;
                    if (InBounds(roadPos))
                    {
                        Vector3Int pos = (Vector3Int)roadPos;
                        roadTileMap.SetTile(pos, RoadMiddle);
                        gridHandler[roadPos.x, roadPos.y] = Grid.ROAD;

                        if (dir == Vector2Int.up || dir == Vector2Int.down)
                            roadTileMap.SetTransformMatrix(pos, Matrix4x4.Rotate(Quaternion.Euler(0, 0, 90)));
                        else
                            roadTileMap.SetTransformMatrix(pos, Matrix4x4.identity);
                    }
                }

                if (EnableSidewalks == true)
                {
                    // Sidewalks
                    bool IsInCenter5x5ButNotCorner(Vector2Int pos, Vector2Int center)
                    {
                        int minX = center.x - 2;
                        int maxX = center.x + 2;
                        int minY = center.y - 2;
                        int maxY = center.y + 2;

                        bool in5x5 = pos.x >= minX && pos.x <= maxX && pos.y >= minY && pos.y <= maxY;
                        bool isCorner = (pos.x == minX || pos.x == maxX) && (pos.y == minY || pos.y == maxY);

                        return in5x5 && !isCorner;
                    }

                    for (int s = 2; s <= SidewalkWidth + 1; s++)
                    {
                        Vector2Int sidewalkPos1 = basePos + perp * (RoadWidth / 2 + s);
                        Vector2Int sidewalkPos2 = basePos - perp * (RoadWidth / 2 + s);

                        bool skipCenter = EnableNorthSouthRoads && EnableEastWestRoads;

                        if (InBounds(sidewalkPos1) &&
                            gridHandler[sidewalkPos1.x, sidewalkPos1.y] != Grid.ROAD &&
                            !(skipCenter && IsInCenter5x5ButNotCorner(sidewalkPos1, center)))
                        {
                            Vector3Int pos = (Vector3Int)sidewalkPos1;
                            roadTileMap.SetTile(pos, Sidewalk);
                            gridHandler[sidewalkPos1.x, sidewalkPos1.y] = Grid.SIDEWALK;
                            SaveTile("floorWallTileMap", pos, Sidewalk);
                        }

                        if (InBounds(sidewalkPos2) &&
                            gridHandler[sidewalkPos2.x, sidewalkPos2.y] != Grid.ROAD &&
                            !(skipCenter && IsInCenter5x5ButNotCorner(sidewalkPos2, center)))
                        {
                            Vector3Int pos = (Vector3Int)sidewalkPos2;
                            roadTileMap.SetTile(pos, Sidewalk);
                            gridHandler[sidewalkPos2.x, sidewalkPos2.y] = Grid.SIDEWALK;
                            SaveTile("floorWallTileMap", pos, Sidewalk);
                        }
                    }
                    
                }
            }

            Vector2Int endOfRoad = center + dir * roadLength;
            roadEnds.Add((endOfRoad + dir, dir)); 
        }

        if (EnableNorthSouthRoads && EnableEastWestRoads && (EnableSidewalks == true))
        {
            Vector3Int pos = (Vector3Int)center;
            roadTileMap.SetTile(pos, CrossRoad);
            gridHandler[center.x, center.y] = Grid.ROAD;
            SaveTile("floorWallTileMap", pos, Sidewalk);
            PlaceIntersectionCorners(center);
        }

        PlaceRoadSidewalkTransitions();

        foreach (var roadEnd in roadEnds)
        {
            PlaceTunnelAtRoadEnd(roadEnd.endPos, roadEnd.dir);
        }
    }
    void PlaceTunnelAtRoadEnd(Vector2Int roadEnd, Vector2Int dir)
    {
        if (!this.isGateTeleport)
        {
            // Default 5x5 behavior: entrance at edge
            for (int dx = -2; dx <= 2; dx++)
            {
                for (int dy = -2; dy <= 2; dy++)
                {
                    Vector2Int offset = new Vector2Int(dx, dy);
                    Vector2Int tilePos = roadEnd + offset;

                    if (!InBounds(tilePos)) continue;

                    Vector3Int pos = (Vector3Int)tilePos;

                    bool isEntranceEdge =
                        (dir == Vector2Int.up && dy == -2) ||
                        (dir == Vector2Int.down && dy == 2) ||
                        (dir == Vector2Int.left && dx == 2) ||
                        (dir == Vector2Int.right && dx == -2);

                    if (isEntranceEdge)
                    {
                        TileBase entranceTile = GetDirectionalTunnelEntranceTile(dir);
                        if (entranceTile != null)
                        {
                            roadTunnelEntranceMap.SetTile(pos, entranceTile);
                            gridHandler[tilePos.x, tilePos.y] = Grid.TUNNEL;
                            SaveTile(roadTunnelEntranceMap.name, pos, entranceTile);
                        }

                        tunnelTeleportPoints[tilePos] = new TunnelTeleportData
                        {
                            destination = GetTunnelDestinationForDirection(tilePos, dir),
                            toProceduralMap = false
                        };
                    }
                    else
                    {
                        if (RoadTunnel != null && gridHandler[tilePos.x, tilePos.y] != Grid.ROAD
                            && gridHandler[tilePos.x, tilePos.y] != Grid.SIDEWALK)
                        {
                            wallTileMap.SetTile(pos, RoadTunnel);
                            gridHandler[tilePos.x, tilePos.y] = Grid.WALL;
                            SaveTile(wallTileMap.name, pos, RoadTunnel);
                        }
                    }
                }
            }
        }
        else
        {
            // Gate teleport logic: move entrance 2 tiles *towards* the road
            Vector2Int shiftedRoadEnd = roadEnd - dir * 2;

            Vector3Int entrancePos = (Vector3Int)shiftedRoadEnd;
            TileBase entranceTile = GetDirectionalTunnelEntranceTile(dir);

            if (entranceTile != null)
            {
                roadTunnelEntranceMap.SetTile(entrancePos, entranceTile);
                gridHandler[shiftedRoadEnd.x, shiftedRoadEnd.y] = Grid.TUNNEL;
                SaveTile(roadTunnelEntranceMap.name, entrancePos, entranceTile);
            }

            tunnelTeleportPoints[shiftedRoadEnd] = new TunnelTeleportData
            {
                destination = GetTunnelDestinationForDirection(shiftedRoadEnd, dir),
                toProceduralMap = true
            };

            // Determine perpendicular direction to road direction
            Vector2Int perpDir;

            if (dir == Vector2Int.left || dir == Vector2Int.right)
            {
                // Road runs horizontally -> tunnels go up/down
                perpDir = Vector2Int.up;
            }
            else
            {
                // Road runs vertically -> tunnels go left/right
                perpDir = Vector2Int.right;
            }

            // Frame three sides of the gate; the side facing the road stays open.
            TileBase borderTile = GetGateBorderTile();
            PlaceGateBorderTile(shiftedRoadEnd + dir, borderTile);
            PlaceGateBorderTile(shiftedRoadEnd + perpDir, borderTile);
            PlaceGateBorderTile(shiftedRoadEnd - perpDir, borderTile);

            // Extend the side walls one additional tile to match the existing tunnel width.
            PlaceGateBorderTile(shiftedRoadEnd + perpDir * 2, borderTile);
            PlaceGateBorderTile(shiftedRoadEnd - perpDir * 2, borderTile);
        }
    }
    private TileBase GetDirectionalTunnelEntranceTile(Vector2Int dir)
    {
        if (dir == Vector2Int.up && NorthRoadTunnelEntrance != null) return NorthRoadTunnelEntrance;
        if (dir == Vector2Int.down && SouthRoadTunnelEntrance != null) return SouthRoadTunnelEntrance;
        if (dir == Vector2Int.left && WestRoadTunnelEntrance != null) return WestRoadTunnelEntrance;
        if (dir == Vector2Int.right && EastRoadTunnelEntrance != null) return EastRoadTunnelEntrance;

        Debug.LogWarning($"No tunnel entrance tile assigned for direction: {dir}");
        return null;
    }
    Vector2Int GetTunnelDestinationForDirection(Vector2Int entrance, Vector2Int dir)
    {
        Vector2Int mirrorEntrance = entrance;

        if (dir == Vector2Int.up)
            mirrorEntrance = new Vector2Int(entrance.x, 5); // Near bottom
        else if (dir == Vector2Int.down)
            mirrorEntrance = new Vector2Int(entrance.x, MapHeight - 6); // Near top
        else if (dir == Vector2Int.left)
            mirrorEntrance = new Vector2Int(MapWidth - 6, entrance.y); // Near right
        else if (dir == Vector2Int.right)
            mirrorEntrance = new Vector2Int(5, entrance.y); // Near left

        // Move one step forward from the entrance in the direction the tunnel would lead out
        Vector2Int destination = mirrorEntrance + dir;

        return destination;
    }

    void PlaceIntersectionCorners(Vector2Int center)
    {
        // Corners around the center are at +/- 1 on X and Y axes
        for (int dx = -1; dx <= 1; dx += 2)
        {
            for (int dy = -1; dy <= 1; dy += 2)
            {
                Vector2Int corner = center + new Vector2Int(dx, dy);
                if (!InBounds(corner)) continue;

                Tile cornerTile = (dx, dy) switch
                {
                    (-1, 1) => CornerNW, // top-left corner
                    (1, 1) => CornerNE,  // top-right corner
                    (-1, -1) => CornerSW, // bottom-left corner
                    (1, -1) => CornerSE,  // bottom-right corner

                    _ => null
                };

                if (cornerTile != null)
                {
                    Vector3Int pos = (Vector3Int)corner;
                    roadTileMap.SetTile(pos, cornerTile);
                    gridHandler[corner.x, corner.y] = Grid.ROAD;
                    SaveTile("roadTileMap", pos, cornerTile);
                }
            }
        }
    }
    void PlaceRoadSidewalkTransitions()
    {
        if (EnableSidewalks == true)
        {
            for (int x = 1; x < MapWidth - 1; x++)
            {
                for (int y = 1; y < MapHeight - 1; y++)
                {
                    if (gridHandler[x, y] == Grid.ROAD)
                    {
                        // Up
                        if (gridHandler[x, y + 2] == Grid.SIDEWALK)
                        {
                            Vector3Int pos = new Vector3Int(x, y + 1, 0);
                            roadTileMap.SetTile(pos, TransitionUp);
                            gridHandler[x, y + 1] = Grid.ROAD;
                            SaveTile("roadTileMap", pos, TransitionUp);
                        }

                        // Down
                        if (gridHandler[x, y - 2] == Grid.SIDEWALK)
                        {
                            Vector3Int pos = new Vector3Int(x, y - 1, 0);
                            roadTileMap.SetTile(pos, TransitionDown);
                            gridHandler[x, y - 1] = Grid.ROAD;
                            SaveTile("roadTileMap", pos, TransitionDown);
                        }

                        // Right
                        if (gridHandler[x + 2, y] == Grid.SIDEWALK)
                        {
                            Vector3Int pos = new Vector3Int(x + 1, y, 0);
                            roadTileMap.SetTile(pos, TransitionRight);
                            gridHandler[x + 1, y] = Grid.ROAD;
                            SaveTile("roadTileMap", pos, TransitionRight);
                        }

                        // Left
                        if (gridHandler[x - 2, y] == Grid.SIDEWALK)
                        {
                            Vector3Int pos = new Vector3Int(x - 1, y, 0);
                            roadTileMap.SetTile(pos, TransitionLeft);
                            gridHandler[x - 1, y] = Grid.ROAD;
                            SaveTile("roadTileMap", pos, TransitionLeft);
                        }
                    }
                }
            }
        }
        

        CreateWalls(); // still safe here
    }
    bool IsEmpty(int x, int y)
    {
        return (gridHandler[x, y] == Grid.FLOOR)
            && (gridHandler[x, y] != Grid.WALL)
            && (gridHandler[x, y] != Grid.DOOR)
            && (gridHandler[x, y] != Grid.SIDEWALK)
            && (gridHandler[x, y] != Grid.HOUSE)
            && (gridHandler[x, y] != Grid.OBSTACLE)
            && (gridHandler[x, y] != Grid.TREE)
            && (gridHandler[x, y] != Grid.ITEM)
            && (gridHandler[x, y] != Grid.TUNNEL)
            && (gridHandler[x, y] != Grid.PATH)
            && (gridHandler[x, y] != Grid.ROAD)
            && (gridHandler[x, y] != Grid.GRASS)
            && (gridHandler[x, y] != Grid.RIVER);
    }
    void GenerateGrassPatches()
    {
        int patchesPlaced = 0;
        int attempts = 0;
        int targetPatchCount = ScaleWildernessCount(grassPatchCount, wildernessGrassPatchCountMultiplier);
        int targetPatchSize = ScaleWildernessCount(grassPatchSize, wildernessGrassPatchSizeMultiplier);
        int attemptLimit = isWildernessMap ? GetScaledPlacementAttemptLimit(targetPatchCount) : 1000;

        while (patchesPlaced < targetPatchCount && attempts < attemptLimit)
        {
            int x = Random.Range(1, MapWidth - 1);
            int y = Random.Range(1, MapHeight - 1);

            // Start only on floor tiles and avoid houses, roads, sidewalks
            if (IsEmpty(x, y))
            {
                GrowGrassPatch(x, y, targetPatchSize);
                patchesPlaced++;
            }

            attempts++;
        }
        if (tidepoolCount > 0)
        {
            GenerateTidepool();
        }
        PlaceTrees();
        PlaceMultipleTileItems();
        SpawnObtainableItems();
        PlaceItems();
        SpawnNPCs();
    }
    private TileBase GetGrassTileForPosition(Vector3Int pos)
    {
        TileBase floorTile = floorTileMap.GetTile(pos);

        if (floorTile == null)
            return WeightedRandom.Pick(TallGrass);

        foreach (var entry in grassByFloor)
        {
            if (entry.floorTile == floorTile)
                return WeightedRandom.Pick(entry.grassTile); 
        }

        return WeightedRandom.Pick(TallGrass); // default fallback
    }

    void GrowGrassPatch(int startX, int startY, int size)
    {
        Queue<Vector2Int> toCheck = new Queue<Vector2Int>();
        HashSet<Vector2Int> visited = new HashSet<Vector2Int>();

        toCheck.Enqueue(new Vector2Int(startX, startY));

        int count = 0;
        while (toCheck.Count > 0 && count < size)
        {
            Vector2Int pos = toCheck.Dequeue();
            if (visited.Contains(pos)) continue;
            visited.Add(pos);

            if (IsEmpty(pos.x, pos.y))
            {
                gridHandler[pos.x, pos.y] = Grid.GRASS;
                Vector3Int tilePos = new Vector3Int(pos.x, pos.y, 0);
                TileBase grassTile = GetGrassTileForPosition(tilePos);

                tallGrassTileMap.SetTile(tilePos, grassTile);
                SaveTile("tallGrassTileMap", tilePos, grassTile);
                count++;

                List<Vector2Int> neighbors = new List<Vector2Int>()
            {
                new Vector2Int(pos.x + 1, pos.y),
                new Vector2Int(pos.x - 1, pos.y),
                new Vector2Int(pos.x, pos.y + 1),
                new Vector2Int(pos.x, pos.y - 1)
            };

                foreach (var neighbor in neighbors)
                {
                    if (Random.value < 0.8f) // controls blob spread
                        toCheck.Enqueue(neighbor);
                }
            }
        }
    }
    void GenerateTidepool()
    {
        int tidepoolsPlaced = 0;
        int attempts = 0;
        while (tidepoolsPlaced < tidepoolCount && attempts < 1000)
        {
            int x = Random.Range(1, MapWidth - 1);
            int y = Random.Range(1, MapHeight - 1);


            int tidepoolSize = Mathf.RoundToInt(Random.Range(2f, 8f));

            // Start only on floor tiles and avoid houses, roads, sidewalks
            if (IsEmpty(x, y))
            {
                GrowTidepool(x, y, tidepoolSize);
                tidepoolsPlaced++;
            }

            attempts++;
        }
    }
    void GeaneratePuddle()
    {
        int puddlesPlaced = 0;
        int attempts = 0;
        while (puddlesPlaced < puddleCount && attempts < 1000)
        {
            int x = Random.Range(1, MapWidth - 1);
            int y = Random.Range(1, MapHeight - 1);


            int puddleSize = Mathf.RoundToInt(Random.Range(2f, 6f));

            // Start only on floor tiles and avoid houses, roads, sidewalks
            if (IsEmpty(x, y))
            {
                GrowPuddle(x, y, puddleSize);
                puddlesPlaced++;
            }

            attempts++;
        }
    }

    void GrowTidepool(int startX, int startY, int size)
    {
        Queue<Vector2Int> toCheck = new Queue<Vector2Int>();
        HashSet<Vector2Int> visited = new HashSet<Vector2Int>();

        toCheck.Enqueue(new Vector2Int(startX, startY));

        int count = 0;
        while (toCheck.Count > 0 && count < size)
        {
            Vector2Int pos = toCheck.Dequeue();
            if (visited.Contains(pos)) continue;
            visited.Add(pos);

            // Only grow on floor tiles that are NOT road, sidewalk, or house tiles
            if (IsEmpty(pos.x, pos.y))
            {
                gridHandler[pos.x, pos.y] = Grid.SOLID;
                Tile Tidepool = WeightedRandom.Pick(Tidepools);
                Vector3Int tilePos = new Vector3Int(pos.x, pos.y, 0);
                nonCollisionLowTileMap.SetTile(tilePos, Tidepool);
                SaveTile("nonCollisionLowTileMap", tilePos, Tidepool);
                count++;

                List<Vector2Int> neighbors = new List<Vector2Int>()
            {
                new Vector2Int(pos.x + 1, pos.y),
                new Vector2Int(pos.x - 1, pos.y),
                new Vector2Int(pos.x, pos.y + 1),
                new Vector2Int(pos.x, pos.y - 1)
            };

                foreach (var neighbor in neighbors)
                {
                    if (Random.value < 0.8f) // controls blob spread
                        toCheck.Enqueue(neighbor);
                }
            }
        }
    }
    void GrowPuddle(int startX, int startY, int size)
    {
        Queue<Vector2Int> toCheck = new Queue<Vector2Int>();
        HashSet<Vector2Int> visited = new HashSet<Vector2Int>();

        toCheck.Enqueue(new Vector2Int(startX, startY));

        int count = 0;
        while (toCheck.Count > 0 && count < size)
        {
            Vector2Int pos = toCheck.Dequeue();
            if (visited.Contains(pos)) continue;
            visited.Add(pos);

            // Only grow on floor tiles that are NOT road, sidewalk, or house tiles
            if (IsEmpty(pos.x, pos.y))
            {
                gridHandler[pos.x, pos.y] = Grid.SOLID;
                TileBase Puddle = WeightedRandom.Pick(Puddles);
                Vector3Int tilePos = new Vector3Int(pos.x, pos.y, 0);
                solidObjectsTileMap.SetTile(tilePos, Puddle);
                SaveTile("solidObjectsTileMap", tilePos, Puddle);
                count++;

                List<Vector2Int> neighbors = new List<Vector2Int>()
            {
                new Vector2Int(pos.x + 1, pos.y),
                new Vector2Int(pos.x - 1, pos.y),
                new Vector2Int(pos.x, pos.y + 1),
                new Vector2Int(pos.x, pos.y - 1)
            };

                foreach (var neighbor in neighbors)
                {
                    if (Random.value < 0.8f) // controls blob spread
                        toCheck.Enqueue(neighbor);
                }
            }
        }
    }


    void PlaceHouses()
    {
        int housesPlaced = 0;
        int attempts = 0;
        int targetHouseCount = isWildernessMap
            ? 0
            : useTownLayout ? Mathf.RoundToInt(NumberOfHouses * townHouseMultiplier) : NumberOfHouses;
        List<Vector2Int> townCells = useTownLayout ? new List<Vector2Int>(townFloorCells) : null;
        Vector2Int houseGroupCenter = townCenter;
        int activeHouseGroup = -1;

        // Max house size to check for space clearance
        int maxHouseWidth = 0;
        int maxHouseHeight = 0;
        if (HousePrefabs != null &&  HousePrefabs.Count > 0)
        {
            while (housesPlaced < targetHouseCount && attempts < 2000)
            {
                attempts++;

                int x;
                int y;
                if (townCells != null && townCells.Count > 0 && attempts < 1800)
                {
                    int group = housesPlaced / 3;
                    if (group != activeHouseGroup)
                    {
                        activeHouseGroup = group;
                        houseGroupCenter = townCells[Random.Range(0, townCells.Count)];
                    }

                    Vector2Int candidate = houseGroupCenter + new Vector2Int(Random.Range(-9, 10), Random.Range(-9, 10));
                    if (!townFloorCells.Contains(candidate))
                        candidate = townCells[Random.Range(0, townCells.Count)];
                    x = candidate.x;
                    y = candidate.y;
                }
                else
                {
                    x = Random.Range(1, MapWidth - maxHouseWidth);
                    y = Random.Range(1, MapHeight - maxHouseHeight);
                }

                HouseTileData selectedHouse = WeightedRandom.Pick(HousePrefabs);

                if (IsAreaClearForHouse(x, y, selectedHouse) && IsEmpty(x, y))
                {
                    // Place roof tiles
                    foreach (var tileData in selectedHouse.roofTiles)
                    {
                        Vector3Int pos = new Vector3Int(x + tileData.offset.x, y + tileData.offset.y, 0);
                        roofTileMap.SetTile(pos, tileData.tile);
                        gridHandler[pos.x, pos.y] = Grid.HOUSEu;
                        SaveTile("roofTileMap", pos, tileData.tile);
                    }

                    // Place solid tiles (walls, collision)
                    foreach (var tileData in selectedHouse.solidTiles)
                    {
                        Vector3Int pos = new Vector3Int(x + tileData.offset.x, y + tileData.offset.y, 0);
                        wallTileMap.SetTile(pos, tileData.tile);
                        gridHandler[pos.x, pos.y] = Grid.HOUSE; // mark as occupied
                        SaveTile("wallTileMap", pos, tileData.tile);
                    }

                    // Place background tiles
                    foreach (var tileData in selectedHouse.backgroundTiles)
                    {
                        Vector3Int pos = new Vector3Int(x + tileData.offset.x, y + tileData.offset.y, 0);
                        nonCollisionLowTileMap2.SetTile(pos, tileData.tile);
                        gridHandler[pos.x, pos.y] = Grid.HOUSE;
                        SaveTile("nonCollisionLowTileMap2", pos, tileData.tile);
                    }

                    // Place door tiles
                    foreach (var tileData in selectedHouse.doorTiles)
                    {
                        Vector3Int pos = new Vector3Int(x + tileData.offset.x, y + tileData.offset.y, 0);

                        doorTileMap.SetTile(pos, tileData.tile);
                        gridHandler[pos.x, pos.y] = Grid.DOOR; // mark as occupied
                        int doorX = pos.x;
                        int doorY = pos.y;
                        SaveTile("doorTileMap", pos, tileData.tile);

                        GeneratePathToSidewalk(doorX, doorY);
                    }

                    housesPlaced++;
                }
            }
        }
        
    }
    void PlaceMultipleTileItems()
    {
        int multipleTileItemsPlaced = 0;
        int attempts = 0;

        // Max house size to check for space clearance
        int maxItemWidth = 0;
        int maxItemHeight = 0;
        if (MultipleTileObstaclePrefabs != null && MultipleTileObstaclePrefabs.Count > 0)
        {
            while (multipleTileItemsPlaced < NumberOfMTItems && attempts < 1000)
            {
                attempts++;

                int x = Random.Range(1, MapWidth - maxItemWidth);
                int y = Random.Range(1, MapHeight - maxItemHeight);

                ObstacleTileData selectedItem = WeightedRandom.Pick(MultipleTileObstaclePrefabs);

                if (IsAreaClearForObstacle(x, y, selectedItem) && IsEmpty(x,y))
                {
                    foreach (var tileData in selectedItem.nonCollisionHighTiles)
                    {
                        Vector3Int pos = new Vector3Int(x + tileData.offset.x, y + tileData.offset.y, 0);
                        nonCollisionHighTileMap.SetTile(pos, tileData.tile);
                        gridHandler[pos.x, pos.y] = Grid.OBSTACLEu;
                        SaveTile("nonCollisionHighTileMap", pos, tileData.tile);
                    }
                    // Place solid tiles (walls, collision)
                    foreach (var tileData in selectedItem.solidTiles)
                    {
                        Vector3Int pos = new Vector3Int(x + tileData.offset.x, y + tileData.offset.y, 0);
                        wallTileMap.SetTile(pos, tileData.tile);
                        gridHandler[pos.x, pos.y] = Grid.OBSTACLE; // mark as occupied
                        SaveTile("wallTileMap", pos, tileData.tile);
                    }
                    foreach (var tileData in selectedItem.nonCollisionLowTiles)
                    {
                        Vector3Int pos = new Vector3Int(x + tileData.offset.x, y + tileData.offset.y, 0);
                        nonCollisionLowTileMap.SetTile(pos, tileData.tile);
                        gridHandler[pos.x, pos.y] = Grid.OBSTACLE; // mark as occupied
                        SaveTile("nonCollisionLowTileMap", pos, tileData.tile);
                    }
                    foreach (var tileData in selectedItem.backgroundTiles)
                    {
                        Vector3Int pos = new Vector3Int(x + tileData.offset.x, y + tileData.offset.y, 0);
                        nonCollisionLowTileMap2.SetTile(pos, tileData.tile);
                        gridHandler[pos.x, pos.y] = Grid.OBSTACLE;
                        SaveTile("nonCollisionLowTileMap2", pos, tileData.tile);
                    }



                    multipleTileItemsPlaced++;
                }
            }
        }
        
    }
    void PlaceTrees()
    {
        int treesPlaced = 0;
        int attempts = 0;
        int targetTreeCount = ScaleWildernessCount(NumberOfTrees, wildernessTreeMultiplier);
        int attemptLimit = isWildernessMap ? GetScaledPlacementAttemptLimit(targetTreeCount) : 1000;

        // Max house size to check for space clearance
        int maxTreeWidth = 0;
        int maxTreeHeight = 0;
        if (TreePrefabs != null && TreePrefabs.Count > 0)
        {
            while (treesPlaced < targetTreeCount && attempts < attemptLimit)
            {
                attempts++;

                int x = Random.Range(1, MapWidth - maxTreeWidth);
                int y = Random.Range(1, MapHeight - maxTreeHeight);

                TreeTileData selectedTree = WeightedRandom.Pick(TreePrefabs);

                if (IsAreaClearForTree(x, y, selectedTree) && IsEmpty(x, y))
                {
                    foreach (var tileData in selectedTree.leafTiles)
                    {
                        Vector3Int pos = new Vector3Int(x + tileData.offset.x, y + tileData.offset.y, 0);
                        leafTileMap.SetTile(pos, tileData.tile);
                        gridHandler[pos.x, pos.y] = Grid.TREEu;
                        SaveTile("leafTileMap", pos, tileData.tile);
                    }
                    // Place solid tiles (walls, collision)
                    foreach (var tileData in selectedTree.solidTiles)
                    {
                        Vector3Int pos = new Vector3Int(x + tileData.offset.x, y + tileData.offset.y, 0);
                        wallTileMap.SetTile(pos, tileData.tile);
                        gridHandler[pos.x, pos.y] = Grid.TREE;
                        SaveTile("wallTileMap", pos, tileData.tile);
                    }
                    foreach (var tileData in selectedTree.rootTiles)
                    {
                        Vector3Int pos = new Vector3Int(x + tileData.offset.x, y + tileData.offset.y, 0);
                        rootTileMap.SetTile(pos, tileData.tile);
                        gridHandler[pos.x, pos.y] = Grid.TREE;
                        SaveTile("rootTileMap", pos, tileData.tile);
                    }
                    foreach (var tileData in selectedTree.backgroundTiles)
                    {
                        Vector3Int pos = new Vector3Int(x + tileData.offset.x, y + tileData.offset.y, 0);
                        nonCollisionLowTileMap2.SetTile(pos, tileData.tile);
                        gridHandler[pos.x, pos.y] = Grid.TREE;
                        SaveTile("nonCollisionLowTileMap2.", pos, tileData.tile);
                    }



                    treesPlaced++;
                }
            }
        }

    }

    private int ScaleWildernessCount(int baseCount, float multiplier)
    {
        if (!isWildernessMap)
            return Mathf.Max(0, baseCount);

        return Mathf.Max(0, Mathf.RoundToInt(Mathf.Max(0, baseCount) * Mathf.Max(0.1f, multiplier)));
    }

    private int GetScaledPlacementAttemptLimit(int targetCount)
    {
        long scaledLimit = System.Math.Max(1000L, (long)targetCount * 100L);
        long mapCellLimit = (long)MapWidth * MapHeight;
        return (int)System.Math.Min(scaledLimit, System.Math.Max(1L, mapCellLimit));
    }

    bool InBounds(int x, int y)
    {
        return x >= 0 && x < MapWidth && y >= 0 && y < MapHeight;
    }
    // Helper: Check if all tiles of the house fit in empty space
    bool IsAreaClearForHouse(int originX, int originY, HouseTileData house)
    {
        foreach (var tileData in house.roofTiles)
        {
            int x = originX + tileData.offset.x;
            int y = originY + tileData.offset.y;
            if (x < 0 || x >= MapWidth || y < 0 || y >= MapHeight) return false;
            if (gridHandler[x, y] == Grid.HOUSEu) return false;
            if (gridHandler[x, y] != Grid.FLOOR) return false; // Only place on floor return false;
        }
        foreach (var tileData in house.solidTiles)
        {
            int x = originX + tileData.offset.x;
            int y = originY + tileData.offset.y;
            if (x < 0 || x >= MapWidth || y < 0 || y >= MapHeight) return false;
            if (gridHandler[x, y] != Grid.FLOOR) return false;
        }
        foreach (var tileData in house.backgroundTiles)
        {
            int x = originX + tileData.offset.x;
            int y = originY + tileData.offset.y;
            if (x < 0 || x >= MapWidth || y < 0 || y >= MapHeight) return false;
            if (gridHandler[x, y] != Grid.FLOOR) return false;
        }
        foreach (var tileData in house.doorTiles)
        {
            int x = originX + tileData.offset.x;
            int y = originY + tileData.offset.y;
            if (x < 0 || x >= MapWidth || y < 0 || y >= MapHeight) return false;
            if (gridHandler[x, y] != Grid.FLOOR) return false;
        }

        return true;
    }
    bool IsAreaClearForObstacle(int originX, int originY, ObstacleTileData obstacle)
    {
        foreach (var tileData in obstacle.nonCollisionHighTiles)
        {
            int x = originX + tileData.offset.x;
            int y = originY + tileData.offset.y;
            if (x < 0 || x >= MapWidth || y < 0 || y >= MapHeight) return false;
            if (gridHandler[x, y] == Grid.OBSTACLEu) return false;
            if (gridHandler[x, y] != Grid.FLOOR) return false;
        }
        foreach (var tileData in obstacle.solidTiles)
        {
            int x = originX + tileData.offset.x;
            int y = originY + tileData.offset.y;
            if (x < 0 || x >= MapWidth || y < 0 || y >= MapHeight) return false;
            if (gridHandler[x, y] != Grid.FLOOR) return false;
        }
        foreach (var tileData in obstacle.backgroundTiles)
        {
            int x = originX + tileData.offset.x;
            int y = originY + tileData.offset.y;
            if (x < 0 || x >= MapWidth || y < 0 || y >= MapHeight) return false;
            if (gridHandler[x, y] != Grid.FLOOR) return false;
        }
        foreach (var tileData in obstacle.nonCollisionLowTiles)
        {
            int x = originX + tileData.offset.x;
            int y = originY + tileData.offset.y;
            if (x < 0 || x >= MapWidth || y < 0 || y >= MapHeight) return false;
            if (gridHandler[x, y] != Grid.FLOOR) return false;
        }

        return true;
    }
    bool IsAreaClearForTree(int originX, int originY, TreeTileData tree)
    {
        foreach (var tileData in tree.leafTiles)
        {
            int x = originX + tileData.offset.x;
            int y = originY + tileData.offset.y;
            if (x < 0 || x >= MapWidth || y < 0 || y >= MapHeight) return false;
            if (gridHandler[x, y] == Grid.TREEu) return false;
            if (gridHandler[x, y] != Grid.FLOOR) return false; 
        }
        foreach (var tileData in tree.solidTiles)
        {
            int x = originX + tileData.offset.x;
            int y = originY + tileData.offset.y;
            if (x < 0 || x >= MapWidth || y < 0 || y >= MapHeight) return false;
            if (gridHandler[x, y] != Grid.FLOOR) return false;
        }
        foreach (var tileData in tree.backgroundTiles)
        {
            int x = originX + tileData.offset.x;
            int y = originY + tileData.offset.y;
            if (x < 0 || x >= MapWidth || y < 0 || y >= MapHeight) return false;
            if (gridHandler[x, y] != Grid.FLOOR) return false;
        }
        foreach (var tileData in tree.rootTiles)
        {
            int x = originX + tileData.offset.x;
            int y = originY + tileData.offset.y;
            if (x < 0 || x >= MapWidth || y < 0 || y >= MapHeight) return false;
            if (gridHandler[x, y] != Grid.FLOOR) return false;
        }

        return true;
    }

    void SpawnNPCs()
    {
        if (NumberOfNPCs <= 0 || NPCPrefabs == null || NPCPrefabs.Count == 0)
            return;

        List<WeightedItem<GameObject>> validPrefabs = new List<WeightedItem<GameObject>>();
        foreach (WeightedItem<GameObject> entry in NPCPrefabs)
        {
            if (entry != null && entry.item != null && entry.weight > 0)
                validPrefabs.Add(entry);
        }

        if (validPrefabs.Count == 0)
            return;

        if (gridHandler == null)
            return;

        List<Vector2Int> candidateCells = new List<Vector2Int>();
        for (int x = 1; x < MapWidth - 1; x++)
        {
            for (int y = 1; y < MapHeight - 1; y++)
            {
                if (IsWalkableGridCell(gridHandler[x, y]))
                    candidateCells.Add(new Vector2Int(x, y));
            }
        }

        for (int i = candidateCells.Count - 1; i > 0; i--)
        {
            int randomIndex = Random.Range(0, i + 1);
            Vector2Int cell = candidateCells[i];
            candidateCells[i] = candidateCells[randomIndex];
            candidateCells[randomIndex] = cell;
        }

        int npcsSpawned = 0;
        foreach (Vector2Int cell in candidateCells)
        {
            if (npcsSpawned >= NumberOfNPCs)
                break;

            Vector3 spawnPosition = new Vector3(cell.x + 0.5f, cell.y + 0.7f, 0f);
            if (IsSpawnPositionOccupied(spawnPosition))
                continue;

            GameObject npcPrefab = WeightedRandom.Pick(validPrefabs);
            if (npcPrefab == null)
                continue;

            Transform npcParent = spawnedObjectsRoot != null ? spawnedObjectsRoot : mapRoot;
            GameObject npc = Instantiate(npcPrefab, spawnPosition, Quaternion.identity);
            if (npcParent != null)
                npc.transform.SetParent(npcParent, true);
            npc.transform.position = spawnPosition;

            NPCController controller = npc.GetComponentInChildren<NPCController>();
            if (controller == null)
                controller = npc.AddComponent<NPCController>();
            controller.SetWanderMap(this);
            controller.CaptureStartingPosition(true);

            spawnedNPCs.Add(npc);
            npcsSpawned++;
        }
    }

    private bool IsSpawnPositionOccupied(Vector3 position)
    {
        Collider2D[] overlaps = Physics2D.OverlapBoxAll(position, new Vector2(0.2f, 0.2f), 0f);
        foreach (Collider2D collider in overlaps)
        {
            if (GameLayers.i != null
                && (GameLayers.i.PlayerLayer.value & (1 << collider.gameObject.layer)) != 0)
                return true;

            if (mapRoot != null
                && (collider.transform == mapRoot || collider.transform.IsChildOf(mapRoot)))
                return true;
        }

        return false;
    }

    public bool IsWalkablePosition(Vector3 worldPosition)
    {
        if (gridHandler == null)
            return false;

        Vector3Int cell = floorTileMap != null
            ? floorTileMap.WorldToCell(worldPosition)
            : Vector3Int.FloorToInt(worldPosition);
        return cell.x >= 0 && cell.x < MapWidth && cell.y >= 0 && cell.y < MapHeight
            && IsWalkableGridCell(gridHandler[cell.x, cell.y]);
    }

    public void DestroySpawnedNPCs()
    {
        foreach (GameObject npc in spawnedNPCs)
        {
            if (npc != null)
                Destroy(npc);
        }

        spawnedNPCs.Clear();
    }
    void SpawnObtainableItems()
    {
        int obtainableItemsSpawned = 0;
        int attempts = 0;

        if (ItemPrefabs.Count > 0)
        {
            while (obtainableItemsSpawned < NumberOfObtainableItems && attempts < 1000)
            {
                attempts++;
                int x = Random.Range(1, MapWidth - 1);
                int y = Random.Range(1, MapHeight - 1);

                if (IsEmpty(x, y))
                {
                    Vector3 spawnPos = new Vector3(x + 0.5f, y + 0.5f, 0f); // Center of tile

                    GameObject itemPrefab = WeightedRandom.Pick(ItemPrefabs);
                    GameObject item = Instantiate(itemPrefab, spawnPos, Quaternion.identity);
                    gridHandler[x, y] = Grid.ITEM;

                    // Make the NPC a child of the map root GameObject
                    item.transform.SetParent(spawnedObjectsRoot, true);

                    obtainableItemsSpawned++;
                }
            }
        }
        
    }
    void GeneratePathToSidewalk(int doorX, int doorY)
    {
        Vector2Int door = new Vector2Int(doorX, doorY);
        Queue<Vector2Int> frontier = new Queue<Vector2Int>();
        Dictionary<Vector2Int, Vector2Int> cameFrom = new Dictionary<Vector2Int, Vector2Int>();
        HashSet<Vector2Int> visited = new HashSet<Vector2Int>();
        Vector2Int[] directions = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        foreach (Vector2Int direction in directions)
        {
            Vector2Int neighbor = door + direction;
            if (InBounds(neighbor) && IsWalkableGridCell(gridHandler[neighbor.x, neighbor.y]))
            {
                frontier.Enqueue(neighbor);
                visited.Add(neighbor);
                cameFrom[neighbor] = door;
            }
        }

        Vector2Int target = new Vector2Int(-1, -1);
        while (frontier.Count > 0)
        {
            Vector2Int current = frontier.Dequeue();
            Grid cell = gridHandler[current.x, current.y];
            if (cell == Grid.ROAD || cell == Grid.SIDEWALK || cell == Grid.PATH)
            {
                target = current;
                break;
            }

            foreach (Vector2Int direction in directions)
            {
                Vector2Int next = current + direction;
                if (!InBounds(next) || visited.Contains(next) || !IsWalkableGridCell(gridHandler[next.x, next.y]))
                    continue;

                visited.Add(next);
                cameFrom[next] = current;
                frontier.Enqueue(next);
            }
        }

        if (target.x < 0)
            return;

        Vector2Int pathCell = target;
        while (cameFrom.TryGetValue(pathCell, out Vector2Int previous) && previous != door)
        {
            pathCell = previous;
            if (gridHandler[pathCell.x, pathCell.y] != Grid.FLOOR)
                continue;

            Vector3Int tilePos = new Vector3Int(pathCell.x, pathCell.y, 0);
            if (Path != null)
            {
                pathTileMap.SetTile(tilePos, Path);
                SaveTile(pathTileMap.name, tilePos, Path);
            }
            gridHandler[pathCell.x, pathCell.y] = Grid.PATH;
        }
    }

    private static bool IsWalkableGridCell(Grid cell)
    {
        return cell == Grid.ROAD || cell == Grid.FLOOR || cell == Grid.PATH || cell == Grid.SIDEWALK || cell == Grid.GRASS;
    }

    void PlaceItems()
    {
        int itemsPlaced = 0;
        int attempts = 0;

        while (itemsPlaced < NumberOfItems && attempts < 1000)
        {
            attempts++;
            int x = Random.Range(1, MapWidth - 1);
            int y = Random.Range(1, MapHeight - 1);

            if (IsEmpty(x, y))
            {
                Tile itemTile = WeightedRandom.Pick(ObstacleTiles);
                Vector3Int pos = new Vector3Int(x, y, 0);

                gridHandler[x, y] = Grid.OBSTACLE;
                itemsTileMap.SetTile(pos, itemTile);
                SaveTile("itemsTileMap", pos, itemTile);
                itemsPlaced++;
            }
        }
        PlaceAnimatedObstacles();
    }
    void PlaceAnimatedObstacles()
    {
        int AnimObstPlaced = 0;
        int attempts = 0;

        while (AnimObstPlaced < NumberOfAnimatedObstacles && attempts < 1000)
        {
            attempts++;
            int x = Random.Range(1, MapWidth - 1);
            int y = Random.Range(1, MapHeight - 1);

            if (IsEmpty(x, y))
            {
                TileBase animObstTile = WeightedRandom.Pick(AnimatedObstacleTiles);
                Vector3Int pos = new Vector3Int(x, y, 0);

                gridHandler[x, y] = Grid.OBSTACLE;
                itemsTileMap.SetTile(pos, animObstTile);
                SaveTile("itemsTileMap", pos, animObstTile);
                AnimObstPlaced ++;
            }
        }
        PlaceBackgroundItems();
    }
    void PlaceBackgroundItems()
    {
        int itemsPlaced = 0;
        int attempts = 0;

        if (BackgroundItemTiles.Count > 0)
        {
            while (itemsPlaced < NumberOfBackgroundItems && attempts < 1000)
            {
                attempts++;
                int x = Random.Range(1, MapWidth - 1);
                int y = Random.Range(1, MapHeight - 1);

                if (IsEmpty(x, y))
                {
                    Tile backgroundItemsTile = WeightedRandom.Pick(BackgroundItemTiles);
                    Vector3Int pos = new Vector3Int(x, y, 0);

                    gridHandler[x, y] = Grid.ITEM;
                    backgroundItemsMap.SetTile(pos, backgroundItemsTile);
                    SaveTile("backgroundItemsTileMap", pos, backgroundItemsTile);
                    itemsPlaced++;
                }
            }
        }
        
    }
    bool IsNearRoad(int x, int y)
    {
        for (int offsetX = -5; offsetX <= 5; offsetX++)
        {
            for (int offsetY = -5; offsetY <= 5; offsetY++)
            {
                int checkX = x + offsetX;
                int checkY = y + offsetY;

                if (InBounds(checkX, checkY) && gridHandler[checkX, checkY] == Grid.ROAD)
                {
                    return true;
                }
            }
        }
        return false;
    }
}