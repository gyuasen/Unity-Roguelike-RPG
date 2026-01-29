using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class RangeHighlighter : MonoBehaviour
{
    public Tilemap overlayTilemap; // 青い表示用 (RangeOverlay)
    public Tilemap baseTilemap;    // 元の床用 (Tilemap)
    private HashSet<Vector2Int> lastReachableTiles = new HashSet<Vector2Int>();
    private Mapcreate mapData;

    void Start()
    {
        mapData = Object.FindFirstObjectByType<Mapcreate>();
    }

    public HashSet<Vector2Int> ShowRange(Vector2Int startPos, int moveDistance)
    {
        ClearRange();
        lastReachableTiles = GetReachableTiles(startPos, moveDistance);
        // 【修正】型を判定せず、直接「青色」を指定してしまう
        // インスペクターで色をいじりたい場合は、この(0, 0, 1, 0.5f)を書き換えてください
        Color highlightColor = new Color(0f, 0f, 1f, 0.5f);

        foreach (var pos in lastReachableTiles)
        {
            Vector3Int tilePos = new Vector3Int(pos.x, pos.y, 0);
            TileBase baseTile = baseTilemap.GetTile(tilePos);

            if (baseTile != null)
            {
                overlayTilemap.SetTile(tilePos, baseTile);
                overlayTilemap.SetTileFlags(tilePos, TileFlags.None);
                overlayTilemap.SetColor(tilePos, highlightColor); // ここで青く塗る
            }
        }
        return lastReachableTiles; // リストをCursorに返す
    }

    public void ClearRange() => overlayTilemap.ClearAllTiles();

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
                // 1. マップの床(1)であること
                // 2. まだ訪問していないこと
                // 3. 【追加】そのマスに他のキャラがいないこと（目的地としてだけでなく、通過も不可にする場合
                var occupant = Object.FindFirstObjectByType<CharactersManager>().GetCharacter(next);
                if (occupant == null)
                {
                    visited.Add(next);
                    queue.Enqueue((next, dist + 1));
                }
            }
        }
        return visited;
    }

public void ShowAttackRange(Vector2Int startPos, int range)
    {
        ClearRange();
        // 攻撃範囲は壁を無視することが多いため、シンプルな距離計算でもOK
        // ここでは移動と同じBFSを使いつつ、色を「赤」にします
        HashSet<Vector2Int> attackTiles = GetReachableTiles(startPos, range);

        Color attackColor = new Color(1f, 0f, 0f, 0.5f); // 半透明の赤

        foreach (var pos in attackTiles)
        {
            Vector3Int tilePos = new Vector3Int(pos.x, pos.y, 0);
            TileBase baseTile = baseTilemap.GetTile(tilePos);
            if (baseTile != null)
            {
                overlayTilemap.SetTile(tilePos, baseTile);
                overlayTilemap.SetTileFlags(tilePos, TileFlags.None);
                overlayTilemap.SetColor(tilePos, attackColor);
            }
        }
    }
    public List<Vector3> GetPath(Vector2Int start, Vector2Int end)
    {
        // ルートを記録するための辞書
        Dictionary<Vector2Int, Vector2Int> parentNodes = new Dictionary<Vector2Int, Vector2Int>();
        Queue<Vector2Int> queue = new Queue<Vector2Int>();

        queue.Enqueue(start);
        parentNodes[start] = start;

        Vector2Int[] directions = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        while (queue.Count > 0)
        {
            Vector2Int current = queue.Dequeue();
            if (current == end) break;

            foreach (var dir in directions)
            {
                Vector2Int next = current + dir;
                // 床(1)であり、かつ他のキャラがいない（目的地以外）マスを通る
                if (mapData.GetTileAt(new Vector3Int(next.x, next.y, 0)) == 1 && !parentNodes.ContainsKey(next))
                {
                    var occupant = Object.FindFirstObjectByType<CharactersManager>().GetCharacter(next);
                    if (occupant == null || next == end)
                    {
                        parentNodes[next] = current;
                        queue.Enqueue(next);
                    }
                }
            }
        }

        // 終点から起点へ逆引きしてルートを構成
        List<Vector3> path = new List<Vector3>();
        Vector2Int curr = end;
        while (curr != start)
        {
            path.Add(new Vector3(curr.x + 0.5f, curr.y + 0.5f, 0));
            if (!parentNodes.ContainsKey(curr)) break;
            curr = parentNodes[curr];
        }
        path.Reverse(); // 起点からの順序に戻す
        return path;
    }
}