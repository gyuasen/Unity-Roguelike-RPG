using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CharacterSpawner : MonoBehaviour
{
    [Header("Spawn Lists")]
    public List<GameObject> playerPrefabs;
    public List<GameObject> enemyPrefabs;

    public List<GameObject> bossPrefabs;
    //プレイヤースポーン時安全範囲を0〜10 の範囲で調整
    [Range(0, 10)]
    [SerializeField] private int safeDistance = 4;//デフォルトで４にする
    [Header("Camera Reference")]
    public CameraFollow cameraFollow;

    public void SpawnCharacter(List<Vector3Int> availablePositions, int enemyCount)
    {
        if (availablePositions == null || availablePositions.Count == 0) return;

        // 1. 敵を確実に一掃
        CharactersManager.Instance.ClearEnemiesOnly();

        // 2. 利用可能な座標リストをコピー（availablePositionsを直接壊さないため）
        List<Vector3Int> points = new List<Vector3Int>(availablePositions);

        int floor = DungeonManager.Instance.currentFloor;
        bool isBossFloor = (floor % 5 == 0);
        List<GameObject> targetEnemyList = isBossFloor ? bossPrefabs : enemyPrefabs;
        int spawnCount = isBossFloor ? 1 : enemyCount;

        // 3. プレイヤーの配置と座標確定
        Character existingPlayer = FindAlivePlayer();
        Vector2Int playerGridPos;

        if (existingPlayer != null)
        {
            // 既存プレイヤーをランダムな地点へ移動
            Vector3Int p = points[Random.Range(0, points.Count)];
            existingPlayer.SetPositionInstant(new Vector2Int(p.x, p.y));
            playerGridPos = new Vector2Int(p.x, p.y);

            // ★重要：プレイヤーの座標を候補から消す（敵と重ならないように）
            points.Remove(p);

            if (cameraFollow != null)
                cameraFollow.SetTarget(existingPlayer.transform, snapNow: true);

            var iup = Object.FindFirstObjectByType<ItemUseProcessor>();
            var ps = existingPlayer.GetComponent<PlayerStatus>();
            if (iup != null && ps != null) iup.SetPlayer(ps);
        }
        else
        {
            // 新規プレイヤーの生成
            GameObject firstPlayer = SpawnFromList(playerPrefabs, points, 1, false);
            Character c = firstPlayer.GetComponent<Character>();
            playerGridPos = c.position;
            // ※SpawnFromList内部で points.RemoveAt(idx) されている前提

            if (cameraFollow != null)
                cameraFollow.SetTarget(firstPlayer.transform, snapNow: true);
        }

        // 4. 【ここが安全圏の確保】
        // プレイヤーの周囲一定マス（safeDistance）以内の座標を敵の候補から削除する
        points.RemoveAll(p => {
            int dist = Mathf.Abs(p.x - playerGridPos.x) + Mathf.Abs(p.y - playerGridPos.y);
            return dist <= safeDistance;
        });

        // 5. 万が一、安全圏を除去しすぎて候補がゼロになったら、全リストから再抽選（フリーズ防止）
        if (points.Count == 0)
        {
            points = new List<Vector3Int>(availablePositions);
            // それでもプレイヤーの位置だけは避ける
            points.Remove(new Vector3Int(playerGridPos.x, playerGridPos.y, 0));
        }

        // 6. 敵の配置実行
        SpawnFromList(targetEnemyList, points, spawnCount, true);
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

        // 今回このメソッドで生成したキャラを一時保存
        List<GameObject> spawnedObjects = new List<GameObject>();
        // 種類ごとのカウント用
        Dictionary<string, int> nameCountMap = new Dictionary<string, int>();

        GameObject first = null;

        // 1. まずは生成してカウントする
        for (int i = 0; i < count; i++)
        {
            if (points.Count == 0) break;

            int idx = Random.Range(0, points.Count);
            Vector3Int p = points[idx];
            points.RemoveAt(idx);

            GameObject prefab = prefabs[Random.Range(0, prefabs.Count)];
            if (prefab == null) continue;

            GameObject clone = Instantiate(prefab);

            // 元の名前（プレハブ名）をタグ代わりに保持
            string baseName = prefab.name;
            clone.name = baseName;

            if (!nameCountMap.ContainsKey(baseName)) nameCountMap[baseName] = 0;
            nameCountMap[baseName]++;

            // キャラクターの設定（座標など）
            Character c = clone.GetComponent<Character>();
            if (c != null)
            {
                c.isEnemy = isEnemy;

                if (isEnemy && EnemyHistoryManager.Instance != null)
                {
                    EnemyHistoryManager.Instance.RegisterEncounter(c);
                }

                c.SetPositionInstant(new Vector2Int(p.x, p.y));
                // プレイヤーならセットアップ（既存ロジック）
                if (!isEnemy) { /* IUPへのセットなど */ }
                CharactersManager.Instance.AddCharacter(c);
            }

            spawnedObjects.Add(clone);
            if (!isEnemy && first == null) first = clone;
        }

        // 2. 名前の最終調整（2体以上いる種類だけ A, B をつける）
        Dictionary<string, int> currentNamingIndex = new Dictionary<string, int>();

        foreach (var obj in spawnedObjects)
        {
            string baseName = obj.name;
            // その種類の敵が2体以上生成されていたら
            if (nameCountMap[baseName] > 1)
            {
                if (!currentNamingIndex.ContainsKey(baseName)) currentNamingIndex[baseName] = 0;

                char suffix = (char)('A' + currentNamingIndex[baseName]);
                obj.name = $"{baseName} {suffix}";

                currentNamingIndex[baseName]++;
            }
            // 1体しかいない場合は obj.name (baseName) のまま
        }

        return first;
    }

}
