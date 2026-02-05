using System.Collections.Generic;
using UnityEngine;

public class CharacterSpawner : MonoBehaviour
{
    [Header("Spawn Lists")]
    public List<GameObject> playerPrefabs;
    public List<GameObject> enemyPrefabs;

    [Header("Camera Reference")]
    public CameraFollow cameraFollow;

    public void SpawnCharacter(List<Vector3Int> availablePositions, int enemyCount)
    {
        if (availablePositions == null || availablePositions.Count == 0) return;

        // ✅ 敵だけ消す（プレイヤーは残す）
        CharactersManager.Instance.ClearEnemiesOnly();

        List<Vector3Int> points = new List<Vector3Int>(availablePositions);

        int floor = DungeonManager.Instance.currentFloor;
        int spawnCount = (floor % 5 == 0) ? 1 : enemyCount;

        // ✅ 既にプレイヤーがいるなら再生成しない
        Character existingPlayer = FindAlivePlayer();

        if (existingPlayer != null)
        {
            // 開始位置へ移動だけする（ポイントは適当な1つを使う）
            Vector3Int p = points[Random.Range(0, points.Count)];
            existingPlayer.SetPositionInstant(new Vector2Int(p.x, p.y));

            // カメラ追従も既存プレイヤーへ
            if (cameraFollow != null)
                cameraFollow.SetTarget(existingPlayer.transform, snapNow: true);

            // ItemUseProcessor の参照も “今のプレイヤー” に合わせる
            var iup = FindFirstObjectByType<ItemUseProcessor>();
            var ps = existingPlayer.GetComponent<PlayerStatus>();
            if (iup != null && ps != null)
                iup.SetPlayer(ps);
        }
        else
        {
            // プレイヤーがいない時だけスポーン
            GameObject firstPlayer = SpawnFromList(playerPrefabs, points, 1, false);

            if (firstPlayer != null && cameraFollow != null)
                cameraFollow.SetTarget(firstPlayer.transform, snapNow: true);
        }

        // 敵は毎回生成
        SpawnFromList(enemyPrefabs, points, spawnCount, true);
    }

    private Character FindAlivePlayer()
    {
        foreach (var c in CharactersManager.Instance.characters)
        {
            if (c == null) continue;
            if (c.isEnemy) continue;
            if (c.IsDead) continue;
            return c;
        }
        return null;
    }

    private GameObject SpawnFromList(List<GameObject> prefabs, List<Vector3Int> points, int count, bool isEnemy)
    {
        if (prefabs == null || prefabs.Count == 0) return null;

        GameObject first = null;

        for (int i = 0; i < count; i++)
        {
            if (points.Count == 0) break;

            int idx = Random.Range(0, points.Count);
            Vector3Int p = points[idx];
            points.RemoveAt(idx);

            GameObject prefab = prefabs[Random.Range(0, prefabs.Count)];
            if (prefab == null) continue;

            GameObject clone = Instantiate(prefab);

            if (!isEnemy && first == null)
                first = clone;

            Character c = clone.GetComponent<Character>();
            if (c != null)
            {
                c.isEnemy = isEnemy;

                // 位置セット
                c.SetPositionInstant(new Vector2Int(p.x, p.y));

                // プレイヤーの場合：ItemUseProcessor に “このクローン” を渡す
                if (!isEnemy)
                {
                    var ps = c.GetComponent<PlayerStatus>();
                    var iup = FindFirstObjectByType<ItemUseProcessor>();
                    if (ps != null && iup != null)
                        iup.SetPlayer(ps);

                    // ✅ 階層移動では ResetToMax しない（HPが毎回全回復する原因）
                    // ps.ResetToMax(); ← 消す
                }

                CharactersManager.Instance.AddCharacter(c);
            }
        }

        return first;
    }
}
