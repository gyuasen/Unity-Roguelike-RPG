using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 攻撃の形をデータとして持つ
[CreateAssetMenu(fileName = "NewAttackPattern", menuName = "SRPG/AttackPattern")]
public class AttackPattern : ScriptableObject
{
    // 相対座標のリスト(0,1)なら一歩上
    public List<Vector2Int> offsets = new List<Vector2Int>();

    //ターゲットが範囲内にいるか
    public bool IsInRange(Vector2Int myPos, Vector2Int targetPos)
    {
        Vector2Int diff = targetPos - myPos;
        return offsets.Contains(diff);
    }
}