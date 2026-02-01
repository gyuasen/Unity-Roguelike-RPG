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

        // フロア切り替え時に確実にリセット
        CharactersManager.Instance.ClearAll();

        List<Vector3Int> points = new List<Vector3Int>(availablePositions);

        int floor = DungeonManager.Instance.currentFloor;
        int spawnCount = (floor % 5 == 0) ? 1 : enemyCount;

        GameObject firstPlayer = SpawnFromList(playerPrefabs, points, 1, false);
        SpawnFromList(enemyPrefabs, points, spawnCount, true);

        if (firstPlayer != null && cameraFollow != null)
        {
            cameraFollow.SetTarget(firstPlayer.transform, snapNow: true);
        }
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
                if (!isEnemy)
                {
                    var ps = c.GetComponent<PlayerStatus>();
                    var iup = FindFirstObjectByType<ItemUseProcessor>();
                    if (ps != null && iup != null)
                        iup.SetPlayer(ps);
                }


                // 1) まず瞬間配置
                c.SetPositionInstant(new Vector2Int(p.x, p.y));

                // 2) プレイヤーならカメラターゲット設定（Snap）
                if (!isEnemy && cameraFollow != null && first == clone)
                {
                    cameraFollow.SetTarget(clone.transform, snapNow: true);
                }

                // ★プレイヤーなら PlayerStatus を確実に初期化（UI更新の土台）
                if (!isEnemy)
                {
                    var ps = c.GetComponent<PlayerStatus>();
                    if (ps != null) ps.ResetToMax();
                }

                CharactersManager.Instance.AddCharacter(c);
            }
        }

        return first;
    }
}
