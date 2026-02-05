using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class Mapcreate : MonoBehaviour
{
    [Header("Tilemap Settings")]
    public Tilemap tilemap;
    public Tile wallTile;
    public Tile stairTile;
    public List<Tile> floorTileList = new List<Tile>();

    [Header("Map Config")]
    public int mapWidth = 20;
    public int mapHeight = 20;
    public int numRooms = 5;
    public int minRoomSize = 5;
    public int maxRoomSize = 10;
    public Vector2Int StairsPos { get; private set; }


    [Header("References")]
    public CharacterSpawner characterSpawner;

    public int[,] dungeonData;
    public List<RectInt> rooms = new List<RectInt>();
    public List<Vector3Int> floorPositions = new List<Vector3Int>();

    private Tile currentFloorTile;
    private int lastTileIndex = -1;

    void Start()
    {
        // DontDestroyのDungeonManagerが古い参照を持つ事故を防ぐ
        if (DungeonManager.Instance != null)
            DungeonManager.Instance.SetMapCreator(this);

        GenerateDungeon();
    }

    public int GetTileAt(Vector3Int pos)
    {
        // dungeonDataが生成前、または範囲外なら即座に返す
        if (dungeonData == null) return -1;
        if (pos.x < 0 || pos.x >= mapWidth || pos.y < 0 || pos.y >= mapHeight) return -1;

        return dungeonData[pos.x, pos.y];
    }

    public void GenerateDungeon()
    {
        CharactersManager.Instance.ClearEnemiesOnly();

        int floor = DungeonManager.Instance.currentFloor;

        mapWidth = 20 + (floor * 2);
        mapHeight = 20 + (floor * 2);

        if (floor == 1 || (floor - 1) % 5 == 0)
            currentFloorTile = PickRandomDifferentTile();

        dungeonData = new int[mapWidth, mapHeight];
        rooms.Clear();
        floorPositions.Clear();

        if (floor % 5 == 0) GenerateBossRoom();
        else GenerateNormalRooms();

        RenderMap(currentFloorTile);
        PlaceStairs();

        int enemyCount = (floor % 5 == 0) ? 1 : 3 + (floor / 2);
        characterSpawner.SpawnCharacter(floorPositions, enemyCount);

        GameManager gm = FindFirstObjectByType<GameManager>();
        if (gm != null) gm.ResetPhaseForNextFloor();
    }

    private Tile PickRandomDifferentTile()
    {
        if (floorTileList.Count == 0) return null;
        if (floorTileList.Count == 1) return floorTileList[0];

        int nextIdx = lastTileIndex;
        while (nextIdx == lastTileIndex)
            nextIdx = Random.Range(0, floorTileList.Count);

        lastTileIndex = nextIdx;
        return floorTileList[nextIdx];
    }

    void GenerateNormalRooms()
    {
        numRooms = 5 + (DungeonManager.Instance.currentFloor / 2);

        for (int i = 0; i < numRooms; i++)
        {
            int w = Random.Range(minRoomSize, maxRoomSize);
            int h = Random.Range(minRoomSize, maxRoomSize);
            int x = Random.Range(1, mapWidth - w - 1);
            int y = Random.Range(1, mapHeight - h - 1);

            RectInt newRoom = new RectInt(x, y, w, h);

            bool overlaps = false;
            foreach (var r in rooms)
                if (newRoom.Overlaps(r)) overlaps = true;

            if (!overlaps)
            {
                rooms.Add(newRoom);
                for (int rx = x; rx < x + w; rx++)
                    for (int ry = y; ry < y + h; ry++)
                        dungeonData[rx, ry] = 1;
            }
        }

        for (int i = 0; i < rooms.Count - 1; i++)
            CreateCorridor(rooms[i].center, rooms[i + 1].center);
    }

    void GenerateBossRoom()
    {
        int m = 5;
        for (int x = m; x < mapWidth - m; x++)
            for (int y = m; y < mapHeight - m; y++)
                dungeonData[x, y] = 1;

        rooms.Add(new RectInt(m, m, mapWidth - m * 2, mapHeight - m * 2));
    }

    void CreateCorridor(Vector2 c1, Vector2 c2)
    {
        Vector2Int cur = Vector2Int.RoundToInt(c1);
        Vector2Int end = Vector2Int.RoundToInt(c2);

        while (cur != end)
        {
            if (cur.x != end.x) cur.x += (end.x > cur.x) ? 1 : -1;
            else if (cur.y != end.y) cur.y += (end.y > cur.y) ? 1 : -1;

            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                    if (cur.x + dx >= 0 && cur.x + dx < mapWidth &&
                        cur.y + dy >= 0 && cur.y + dy < mapHeight)
                        dungeonData[cur.x + dx, cur.y + dy] = 1;
        }
    }

    void RenderMap(Tile f)
    {
        tilemap.ClearAllTiles();

        for (int x = 0; x < mapWidth; x++)
        {
            for (int y = 0; y < mapHeight; y++)
            {
                Vector3Int p = new Vector3Int(x, y, 0);

                if (dungeonData[x, y] == 1)
                {
                    tilemap.SetTile(p, f);
                    floorPositions.Add(p);
                }
                else
                {
                    tilemap.SetTile(p, wallTile);
                }
            }
        }
    }

    void PlaceStairs()
    {
        if (rooms.Count == 0) return;

        StairsPos = Vector2Int.RoundToInt(rooms[rooms.Count - 1].center);

        var cell = new Vector3Int(StairsPos.x, StairsPos.y, 0);
        tilemap.SetTile(cell, stairTile);
    }

}
