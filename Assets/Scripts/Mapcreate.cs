using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class Mapcreate : MonoBehaviour

{
    [Header("Tilemap Settings")]
    public Tilemap tilemap;
    public Tile wallTile;
    public Tile floorTile;

    [Header("Map Config")]
    public int mapWidth = 50;
    public int mapHeight = 50;
    public int numRooms = 10;
    public int minRoomSize = 5;
    public int maxRoomSize = 10;

    [Header("References")]
    public CharacterSpawner characterSpawner;
    public CameraAdjuster cameraAdjuster; // 追加

    public int[,] dungeonData;
    // 外部からデータを読み取れるように public に変更
    private List<RectInt> rooms = new List<RectInt>();
    public List<Vector3Int> floorPositions = new List<Vector3Int>();

    void Start()
    {
        GenerateDungeon();
    }

    // 他のスクリプトから「ここは何のタイル？」と聞くための関数
    public int GetTileAt(Vector3Int pos)
    {
        if (pos.x >= 0 && pos.x < mapWidth && pos.y >= 0 && pos.y < mapHeight)
        {
            return dungeonData[pos.x, pos.y];
        }
        return -1; // 範囲外
    }
    void GenerateDungeon()
    {
        dungeonData = new int[mapWidth, mapHeight];
        rooms.Clear();
        floorPositions.Clear();

        // 1. 部屋の生成
        for (int i = 0; i < numRooms; i++)
        {
            int w = Random.Range(minRoomSize, maxRoomSize);
            int h = Random.Range(minRoomSize, maxRoomSize);
            int x = Random.Range(1, mapWidth - w - 1);
            int y = Random.Range(1, mapHeight - h - 1);

            RectInt newRoom = new RectInt(x, y, w, h);
            bool overlaps = false;
            foreach (var r in rooms) { if (newRoom.Overlaps(r)) { overlaps = true; break; } }

            if (!overlaps)
            {
                rooms.Add(newRoom);
                for (int rx = x; rx < x + w; rx++)
                    for (int ry = y; ry < y + h; ry++)
                        dungeonData[rx, ry] = 1; // 床
            }
        }

        // 2. 通路の生成 (部屋同士を繋ぐ)
        for (int i = 0; i < rooms.Count - 1; i++)
        {
            CreateCorridor(rooms[i].center, rooms[i + 1].center);
        }

        // 3. タイルマップへの描画 (2D平面)
        RenderMap();

        // 4. キャラクターのスポーン
        if (characterSpawner != null)
        {
            characterSpawner.SpawnCharacter(floorPositions);
        }

        /* 追加：カメラをマップにフィットさせる
        if (cameraAdjuster != null)
        {
            cameraAdjuster.FitToMap(mapWidth, mapHeight);
        }*/
    }

    void CreateCorridor(Vector2 center1, Vector2 center2)
    {
        Vector2Int start = new Vector2Int((int)center1.x, (int)center1.y);
        Vector2Int end = new Vector2Int((int)center2.x, (int)center2.y);

        Vector2Int current = start;
        while (current != end)
        {
            if (current.x != end.x) current.x += (end.x > current.x) ? 1 : -1;
            else if (current.y != end.y) current.y += (end.y > current.y) ? 1 : -1;

            if (current.x >= 0 && current.x < mapWidth && current.y >= 0 && current.y < mapHeight)
                dungeonData[current.x, current.y] = 1;
        }
    }

    void RenderMap()
    {
        tilemap.ClearAllTiles();
        for (int x = 0; x < mapWidth; x++)
        {
            for (int y = 0; y < mapHeight; y++)
            {
                Vector3Int pos = new Vector3Int(x, y, 0); // Zは常に0
                if (dungeonData[x, y] == 1)
                {
                    tilemap.SetTile(pos, floorTile);
                    floorPositions.Add(pos);
                }
                else
                {
                    tilemap.SetTile(pos, wallTile);
                }
            }
        }
    }
}