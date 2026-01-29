using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEditor.PlayerSettings;

public class CharacterSpawner : MonoBehaviour
{
    [Header("Spawn Lists")]
    public List<GameObject> playerPrefabs; // 味方のリスト
    public List<GameObject> enemyPrefabs;  // 敵のリスト

    [Header("Camera Reference")]
    public CameraFollow cameraFollow; // カメラ追従用

    // ★メソッド名を GameManager から呼ばれている「SpawnCharacter」に合わせる
    public void SpawnCharacter(List<Vector3Int> availablePositions)
    {
        if (availablePositions == null || availablePositions.Count == 0) return;

        List<Vector3Int> spawnablePoints = new List<Vector3Int>(availablePositions);

        // 1. 味方を生成（戻り値で一人目を受け取る）
        GameObject firstPlayer = SpawnFromList(playerPrefabs, spawnablePoints);

        // 2. 敵を生成
        SpawnFromList(enemyPrefabs, spawnablePoints);

        // ★一人目の味方にカメラを合わせる
        if (firstPlayer != null && cameraFollow != null)
        {
            cameraFollow.target = firstPlayer.transform;
            cameraFollow.SnapToTarget();
        }
    }

    // 内部で使う生成ロジック（最初に生成したオブジェクトを返すように変更）
    private GameObject SpawnFromList(List<GameObject> prefabs, List<Vector3Int> spawnablePoints)
    {
        if (prefabs == null || prefabs.Count == 0) return null;

        var manager = Object.FindFirstObjectByType<CharactersManager>();
        GameObject firstClone = null;

        foreach (GameObject prefab in prefabs)
        {
            if (spawnablePoints.Count == 0 || prefab == null) break;

            int randomIndex = Random.Range(0, spawnablePoints.Count);
            Vector3Int pos = spawnablePoints[randomIndex];
            spawnablePoints.RemoveAt(randomIndex);

            GameObject clone = Instantiate(prefab, new Vector3(pos.x + 0.5f, pos.y + 0.5f, 0), Quaternion.identity);

            // 最初の一人目を保持
            if (firstClone == null) firstClone = clone;

            Character charScript = clone.GetComponent<Character>();
            if (charScript != null)
            {
                charScript.SetPosition(new Vector2Int(pos.x, pos.y));
                if (manager != null) manager.RegisterCharacter(charScript);
            }
        }
        return firstClone;
    }
}