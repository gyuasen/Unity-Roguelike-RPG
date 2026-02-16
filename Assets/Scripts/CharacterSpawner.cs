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

        //敵だけ消す
        CharactersManager.Instance.ClearEnemiesOnly();

        List<Vector3Int> points = new List<Vector3Int>(availablePositions);

        int floor = DungeonManager.Instance.currentFloor;

        //ボス階判定（5の倍数の階）
        bool isBossFloor = (floor % 5 == 0);

        //ボス階ならボスリスト、それ以外は通常敵リストを使用するように選択
        List<GameObject> targetEnemyList = isBossFloor ? bossPrefabs : enemyPrefabs;

        //ボス階なら1体、それ以外なら指定された数にする
        int spawnCount = isBossFloor ? 1 : enemyCount;

        //既にプレイヤーがいるなら再生成しない　プレイヤーの保持のため
        Character existingPlayer = FindAlivePlayer();
        Vector2Int playerGridPos;

        if (existingPlayer != null)
        {
            //開始位置へ移動だけする
            Vector3Int p = points[Random.Range(0, points.Count)];
            existingPlayer.SetPositionInstant(new Vector2Int(p.x, p.y));
            playerGridPos = new Vector2Int(p.x, p.y); // 現在の位置を記録

            // カメラもプレイヤーの位置へ
            if (cameraFollow != null)
                cameraFollow.SetTarget(existingPlayer.transform, snapNow: true);

            // ItemUseProcessorの参照もプレイヤーに合わせるようにする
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

            // 新しく生成されたプレイヤーの位置を取得する
            Character c = firstPlayer.GetComponent<Character>();
            playerGridPos = c.position;
        }

         // 敵の配置前の「安全圏」の確保 
        Vector2Int finalPlayerPos = playerGridPos; 

        points.RemoveAll(p => {
            int dist = Mathf.Abs(p.x - finalPlayerPos.x) + Mathf.Abs(p.y - finalPlayerPos.y);
            return dist <= safeDistance;
        });

        //もしも安全圏を除去しすぎて候補がなくなってしまった場合全リストから選ぶ
        if (points.Count == 0) points = new List<Vector3Int>(availablePositions);

        //敵の配置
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
