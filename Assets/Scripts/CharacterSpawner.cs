using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CharacterSpawner : MonoBehaviour
{
    [Header("Spawn Lists")]
    public List<GameObject> playerPrefabs;
    public List<GameObject> enemyPrefabs;

    // ★追加：ボス専用のプレハブリスト（インスペクターで設定してください）
    public List<GameObject> bossPrefabs;
    // ★追加：インスペクターから 0〜10 の範囲で調整可能にする
    [Range(0, 10)]
    [SerializeField] private int safeDistance = 4;
    [Header("Camera Reference")]
    public CameraFollow cameraFollow;

    public void SpawnCharacter(List<Vector3Int> availablePositions, int enemyCount)
    {
        if (availablePositions == null || availablePositions.Count == 0) return;

        // ✅ 敵だけ消す（プレイヤーは残す）
        CharactersManager.Instance.ClearEnemiesOnly();

        List<Vector3Int> points = new List<Vector3Int>(availablePositions);

        int floor = DungeonManager.Instance.currentFloor;

        // ★ボス階判定（5の倍数階）
        bool isBossFloor = (floor % 5 == 0);

        // ★ボス階ならボスリスト、それ以外なら通常敵リストを選択
        List<GameObject> targetEnemyList = isBossFloor ? bossPrefabs : enemyPrefabs;

        // ★ボス階なら1体、それ以外なら指定された数
        int spawnCount = isBossFloor ? 1 : enemyCount;

        // ✅ 既にプレイヤーがいるなら再生成しない
        Character existingPlayer = FindAlivePlayer();
        Vector2Int playerGridPos;

        if (existingPlayer != null)
        {
            // 開始位置へ移動だけする（ポイントは適当な1つを使う）
            Vector3Int p = points[Random.Range(0, points.Count)];
            existingPlayer.SetPositionInstant(new Vector2Int(p.x, p.y));
            playerGridPos = new Vector2Int(p.x, p.y); // 現在位置を記録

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

            // 新しく生成されたプレイヤーの位置を取得
            Character c = firstPlayer.GetComponent<Character>();
            playerGridPos = c.position;
        }

         // --- 2. 敵の配置前の「安全圏」の確保 ---
        // ★修正：ハードコードしていた 4 を、インスペクターの変数 safeDistance に変更
        Vector2Int finalPlayerPos = playerGridPos; // ラムダ式内で使うためのコピー

        points.RemoveAll(p => {
            int dist = Mathf.Abs(p.x - finalPlayerPos.x) + Mathf.Abs(p.y - finalPlayerPos.y);
            return dist <= safeDistance;
        });

        // 保険：もし安全圏を除去しすぎて候補がなくなったら全リストから選ぶ
        if (points.Count == 0) points = new List<Vector3Int>(availablePositions);

        // --- 3. 敵の配置 ---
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
        if (prefabs == null || prefabs.Count == 0)
        {
            Debug.LogWarning($"[CharacterSpawner] {(isEnemy ? "敵" : "プレイヤー")}のプレハブリストが空です。");
            return null;
        }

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
                }

                CharactersManager.Instance.AddCharacter(c);
            }
        }

        return first;
    }
}
