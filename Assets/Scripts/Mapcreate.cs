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
        // DontDestroyのDungeonManagerにより古い参照を持つ場合の事故を防ぐ
        if (DungeonManager.Instance != null)
            DungeonManager.Instance.SetMapCreator(this);

        GenerateDungeon();
    }

    public int GetTileAt(Vector3Int pos)
    {
        // dungeonDataが生成前、または範囲外なら即座に返すようにする
        if (dungeonData == null) return -1;
        if (pos.x < 0 || pos.x >= mapWidth || pos.y < 0 || pos.y >= mapHeight) return -1;

        return dungeonData[pos.x, pos.y];
    }

    public void GenerateDungeon()
    {
        CharactersManager.Instance.ClearEnemiesOnly();
        ClearAllTraps();
        int floor = DungeonManager.Instance.currentFloor;

        bool isBossFloor = (floor % 5 == 0);
        //タイルとBGMの決定
        if (isBossFloor)
        {
            // ボス階ならボスBGM
            if (DungeonManager.Instance != null)
            {
                DungeonManager.Instance.UpdateBgm(DungeonManager.Instance.BossBgmClip);
            }
        }
        else if (floor == 1 || (floor - 1) % 5 == 0)
        {
            //最初の階、または5n+1階層になるたび切り替え
            currentFloorTile = PickRandomDifferentTile();
            //通常の曲リストからランダムに選んで再生
            AudioClip nextBgm = DungeonManager.Instance.GetRandomNormalBgm();
            DungeonManager.Instance.UpdateBgm(nextBgm);
        }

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


        // ここで呼び出す（これでリトライ後も5になる）
        CameraAdjuster adjuster = FindFirstObjectByType<CameraAdjuster>();
        if (adjuster != null)
        {
            adjuster.FitToMap(mapWidth, mapHeight);
        }

        int enemyCount = (floor % 5 == 0) ? 1 : 3 + (floor / 2);
        characterSpawner.SpawnCharacter(floorPositions, enemyCount);

        GameManager gm = Object.FindFirstObjectByType<GameManager>();
        if (gm != null)
        {
            gm.ResetPhaseForNextFloor();
        }
    }
    private void ClearAllTraps()
    {
        // リスト管理(CharactersManager)を使っている場合は逆順で回して消す
        var trapList = CharactersManager.Instance.activeTraps;
        for (int i = trapList.Count - 1; i >= 0; i--)
        {
            if (trapList[i] != null)
            {
                Destroy(trapList[i].gameObject);
            }
        }
        // リスト自体も空にする
        trapList.Clear();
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
        floorPositions.Clear();
        rooms.Clear();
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
        floorPositions = new List<Vector3Int>(new System.Collections.Generic.HashSet<Vector3Int>(floorPositions));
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

        //マップの外側をどれくらい壁で埋めるか。画面外をカバーのため
        int margin = 15;

        for (int x = -margin; x < mapWidth + margin; x++)
        {
            for (int y = -margin; y < mapHeight + margin; y++)
            {
                Vector3Int p = new Vector3Int(x, y, 0);

                //本来のマップ範囲内かどうかを判定
                bool isInsideMap = (x >= 0 && x < mapWidth && y >= 0 && y < mapHeight);

                if (isInsideMap && dungeonData[x, y] == 1)
                {
                    //床を設置
                    tilemap.SetTile(p, f);
                    floorPositions.Add(p);
                }
                else
                {
                    //マップ外、またはマップ内の壁データの部分はすべて壁で埋める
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
