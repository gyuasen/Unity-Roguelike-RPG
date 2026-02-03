using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class RangeHighlighter : MonoBehaviour
{
    public Tilemap overlayTilemap;
    public Tilemap baseTilemap;

    private HashSet<Vector2Int> lastReachableTiles = new HashSet<Vector2Int>();
    private Mapcreate mapData;

    void Start()
    {
        mapData = Object.FindFirstObjectByType<Mapcreate>();
    }

    public HashSet<Vector2Int> ShowRange(Vector2Int startPos, int moveDistance)
    {
        if (mapData == null) mapData = Object.FindFirstObjectByType<Mapcreate>();

        ClearRange();
        lastReachableTiles = GetReachableTiles(startPos, moveDistance);

        Color highlightColor = new Color(0f, 0f, 1f, 0.5f);

        foreach (var pos in lastReachableTiles)
        {
            Vector3Int tilePos = new Vector3Int(pos.x, pos.y, 0);
            TileBase baseTile = baseTilemap.GetTile(tilePos);
            if (baseTile == null) continue;

            overlayTilemap.SetTile(tilePos, baseTile);
            overlayTilemap.SetTileFlags(tilePos, TileFlags.None);
            overlayTilemap.SetColor(tilePos, highlightColor);
        }
        return lastReachableTiles;
    }

    public void ClearRange()
    {
        if (overlayTilemap != null) overlayTilemap.ClearAllTiles();
    }

    private HashSet<Vector2Int> GetReachableTiles(Vector2Int start, int range)
    {
        HashSet<Vector2Int> visited = new HashSet<Vector2Int>();
        Queue<(Vector2Int pos, int dist)> queue = new Queue<(Vector2Int, int)>();

        queue.Enqueue((start, 0));
        visited.Add(start);

        Vector2Int[] directions = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        while (queue.Count > 0)
        {
            var (current, dist) = queue.Dequeue();
            if (dist >= range) continue;

            foreach (var dir in directions)
            {
                Vector2Int next = current + dir;
                if (mapData.GetTileAt(new Vector3Int(next.x, next.y, 0)) == 1)
                {
                    if (!visited.Contains(next))
                    {
                        visited.Add(next);
                        queue.Enqueue((next, dist + 1));
                    }
                }
            }
        }
        return visited;
    }

    public void ShowAttackRange(Vector2Int startPos, int range)
    {
        //ClearRange();

        HashSet<Vector2Int> attackTiles = GetReachableTiles(startPos, range);
        Color attackColor = new Color(1f, 0f, 0f, 0.5f);

        foreach (var pos in attackTiles)
        {
            Vector3Int tilePos = new Vector3Int(pos.x, pos.y, 0);
            TileBase baseTile = baseTilemap.GetTile(tilePos);
            if (baseTile == null) continue;

            overlayTilemap.SetTile(tilePos, baseTile);
            overlayTilemap.SetTileFlags(tilePos, TileFlags.None);
            overlayTilemap.SetColor(tilePos, attackColor);
        }
    }

    public List<Vector3> GetPath(Vector2Int start, Vector2Int end)
    {
        if (mapData == null) mapData = Object.FindFirstObjectByType<Mapcreate>();

        Dictionary<Vector2Int, Vector2Int> parent = new Dictionary<Vector2Int, Vector2Int>();
        Queue<Vector2Int> queue = new Queue<Vector2Int>();

        queue.Enqueue(start);
        parent[start] = start;

        Vector2Int[] directions = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        while (queue.Count > 0)
        {
            Vector2Int current = queue.Dequeue();
            if (current == end) break;

            foreach (var dir in directions)
            {
                Vector2Int next = current + dir;

                if (parent.ContainsKey(next)) continue;
                if (mapData.GetTileAt(new Vector3Int(next.x, next.y, 0)) != 1) continue;

                // 目的地以外は他キャラ通行不可
                var occupant = CharactersManager.Instance.GetCharacter(next);
                if (occupant != null && next != end) continue;

                parent[next] = current;
                queue.Enqueue(next);
            }
        }

        // ルート構築
        if (!parent.ContainsKey(end)) return new List<Vector3>(); // 到達不可

        List<Vector3> path = new List<Vector3>();
        Vector2Int cur = end;

        while (cur != start)
        {
            path.Add(new Vector3(cur.x + 0.5f, cur.y + 0.5f, 0));
            cur = parent[cur];
        }

        path.Reverse();
        return path;
    }
}
