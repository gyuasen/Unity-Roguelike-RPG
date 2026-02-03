using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 攻撃の形をデータとして持てるようにする
[CreateAssetMenu(fileName = "NewAttackPattern", menuName = "SRPG/AttackPattern")]
public class AttackPattern : ScriptableObject
{
    // 相対座標のリスト（(0,1)なら一歩上、(0,2)なら二歩上など）
    public List<Vector2Int> offsets = new List<Vector2Int>();

    // 判定用：ターゲットが範囲内にいるか
    public bool IsInRange(Vector2Int myPos, Vector2Int targetPos)
    {
        Vector2Int diff = targetPos - myPos;
        return offsets.Contains(diff);
    }

    /* プリセット：ひし形（射程指定）を生成する機能など
    public void SetDiamond(int range)
    {
        offsets.Clear();
        for (int x = -range; x <= range; x++)
        {
            for (int y = -range; y <= range; y++)
            {
                if (Mathf.Abs(x) + Mathf.Abs(y) <= range && (x != 0 || y != 0))
                    offsets.Add(new Vector2Int(x, y));
            }
        }
    }*/
}