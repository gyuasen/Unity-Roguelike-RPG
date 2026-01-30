using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEditor.PlayerSettings;

public class CharacterSpawner : MonoBehaviour
{
    //カーソルのSpritenのためだけスクリプト
    [Header("Spawn Lists")]
    public List<GameObject> playerPrefabs; // 味方のリスト
    public List<GameObject> enemyPrefabs;  // 敵のリスト

    [Header("Camera Reference")]
    public CameraFollow cameraFollow; // カメラ追従用

    // ★メソッド名を GameManager から呼ばれている「SpawnCharacter」に合わせる
    public void SpawnCharacter(List<Vector3Int> availablePositions, int enemyCount)
    {
        if (availablePositions == null || availablePositions.Count == 0) return;
        List<Vector3Int> spawnablePoints = new List<Vector3Int>(availablePositions);

        // 階層情報の取得（DungeonManagerから）
        int floor = DungeonManager.Instance.currentFloor;
        // 5n階なら敵の数は1体（ボス）、それ以外は引数のenemyCount
        int spawnCount = (floor % 5 == 0) ? 1 : enemyCount;

        // 1. 味方生成（引数3つ目を 1 に固定）
        GameObject firstPlayer = SpawnFromList(playerPrefabs, spawnablePoints, 1);

        // 2. 敵生成（階層に応じた数）
        SpawnFromList(enemyPrefabs, spawnablePoints, spawnCount);

        if (firstPlayer != null && cameraFollow != null)
        {
            cameraFollow.target = firstPlayer.transform;
            cameraFollow.SnapToTarget();
        }
    }

    private GameObject SpawnFromList(List<GameObject> prefabs, List<Vector3Int> points, int count)
    {
        if (prefabs == null || prefabs.Count == 0) return null;

        GameObject first = null;
        // ループの条件を修正
        for (int i = 0; i < count; i++)
        {
            if (points.Count == 0) break;

            // ランダムな位置を選択
            int randomIndex = Random.Range(0, points.Count);
            Vector3Int p = points[randomIndex];
            points.RemoveAt(randomIndex);

            // リストからランダムにプレハブを選択
            GameObject prefab = prefabs[Random.Range(0, prefabs.Count)];
            if (prefab == null) continue;

            GameObject clone = Instantiate(prefab, new Vector3(p.x + 0.5f, p.y + 0.5f, 0), Quaternion.identity);
            if (first == null) first = clone;

            Character c = clone.GetComponent<Character>();
            if (c != null)
            {
                c.SetPosition(new Vector2Int(p.x, p.y));
                // 変数名をあなたのコードにある「charManager」または「manager」に合わせて修正
                // 以前のコードで FindFirstObjectByType で取得していた manager を使用
                var manager = Object.FindFirstObjectByType<CharactersManager>();
                if (manager != null) manager.RegisterCharacter(c);
            }
        }
        return first;
    }
}