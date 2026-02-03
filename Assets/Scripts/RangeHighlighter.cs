using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class RangeHighlighter : MonoBehaviour
{
    public Tilemap overlayTilemap;
    public Tilemap baseTilemap;
    private Mapcreate mapData;

    void Start() { mapData = Object.FindFirstObjectByType<Mapcreate>(); }

    public void ClearRange() { if (overlayTilemap != null) overlayTilemap.ClearAllTiles(); }

    // 移動範囲の表示（青）
    public HashSet<Vector2Int> ShowRange(Vector2Int startPos, int moveDistance)
    {
        ClearRange();
        HashSet<Vector2Int> tiles = GetReachableTiles(startPos, moveDistance);
        DrawTiles(tiles, new Color(0f, 0f, 1f, 0.5f));
        return tiles;
    }

    // ★重要：カスタムパターンまたはひし形射程の表示（赤）
    public void ShowCustomAttackRange(Character c)
    {
        if (c.attackPattern != null && c.attackPattern.offsets.Count > 0)
        {
            HashSet<Vector2Int> tiles = new HashSet<Vector2Int>();
            // 自身の位置にオフセットを足して表示マスを計算
            foreach (var off in c.attackPattern.offsets) tiles.Add(c.position + off);
            DrawTiles(tiles, new Color(1f, 0f, 0f, 0.5f));
        }
        else
        {
            // パターンがない場合は従来通りBFSでひし形に広げる
            HashSet<Vector2Int> tiles = GetReachableTiles(c.position, c.attackRange);
            DrawTiles(tiles, new Color(1f, 0f, 0f, 0.5f));
        }
    }

    // 指定された座標リストをタイルマップに描画
    private void DrawTiles(HashSet<Vector2Int> tiles, Color color)
    {
        foreach (var pos in tiles)
        {
            Vector3Int p = new Vector3Int(pos.x, pos.y, 0);

            // タイルが存在する場合のみ描画
            TileBase tile = baseTilemap.GetTile(p);
            if (tile != null)
            {
                overlayTilemap.SetTile(p, tile);

                // ★重要：これがないと色が更新されなかったりバグったりします
                overlayTilemap.SetTileFlags(p, TileFlags.None);
                overlayTilemap.SetColor(p, color);
            }
        }
    }

    // BFSアルゴリズムによる範囲探索（4方向限定＝ひし形）
    private HashSet<Vector2Int> GetReachableTiles(Vector2Int start, int range)
    {
        HashSet<Vector2Int> visited = new HashSet<Vector2Int>();
        Queue<(Vector2Int pos, int dist)> q = new Queue<(Vector2Int, int)>();
        q.Enqueue((start, 0)); visited.Add(start);

        // 4方向のみ（マンハッタン距離と一致させる）
        Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        while (q.Count > 0)
        {
            var (curr, d) = q.Dequeue();
            if (d >= range) continue;
            foreach (var dir in dirs)
            {
                Vector2Int next = curr + dir;
                if (mapData.GetTileAt(new Vector3Int(next.x, next.y, 0)) == 1 && !visited.Contains(next))
                {
                    visited.Add(next); q.Enqueue((next, d + 1));
                }
            }
        }
        return visited;
    }
    /// A地点からB地点までの最短経路を計算し、ワールド座標のリストで返す
    public List<Vector3> GetPath(Vector2Int start, Vector2Int end)
    {
        if (mapData == null) mapData = Object.FindFirstObjectByType<Mapcreate>();

        // 親ノードを記録する辞書（経路復元用）
        Dictionary<Vector2Int, Vector2Int> parentMap = new Dictionary<Vector2Int, Vector2Int>();
        Queue<Vector2Int> queue = new Queue<Vector2Int>();

        queue.Enqueue(start);
        parentMap[start] = start; // スタート地点の親は自分

        Vector2Int[] directions = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        while (queue.Count > 0)
        {
            Vector2Int current = queue.Dequeue();
            if (current == end) break; // 目的地に到達

            foreach (var dir in directions)
            {
                Vector2Int next = current + dir;

                // 1. すでに探索済みか
                if (parentMap.ContainsKey(next)) continue;

                // 2. 床があるか（Mapcreateのデータ参照）
                if (mapData.GetTileAt(new Vector3Int(next.x, next.y, 0)) != 1) continue;

                // 3. 他のキャラクターが邪魔していないか（目的地ならOK）
                var occupant = CharactersManager.Instance.GetCharacter(next);
                if (occupant != null && next != end) continue;

                parentMap[next] = current;
                queue.Enqueue(next);
            }
        }

        // 目的地までの経路が見つからなかった場合
        if (!parentMap.ContainsKey(end)) return new List<Vector3>();

        // 親を辿って経路をリスト化（逆順）
        List<Vector3> path = new List<Vector3>();
        Vector2Int curr = end;

        while (curr != start)
        {
            // タイルの中央座標(0.5f)に補正してリストに追加
            path.Add(new Vector3(curr.x + 0.5f, curr.y + 0.5f, 0));
            curr = parentMap[curr];
        }

        // リストを反転させてスタート→ゴール順にする
        path.Reverse();
        return path;
    }
}