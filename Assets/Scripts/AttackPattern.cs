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

    public bool HasLineOfSight(Vector2Int myPos, Vector2Int targetPos, Mapcreate map)
    {
        // ターゲットがそもそも射程外ならNG
        if (!IsInRange(myPos, targetPos)) return false;

        // ブレゼンハムのアルゴリズム的な簡易レイキャスト
        Vector2 diff = (Vector2)targetPos - myPos;
        int steps = Mathf.RoundToInt(Mathf.Max(Mathf.Abs(diff.x), Mathf.Abs(diff.y)));

        for (int i = 1; i < steps; i++)
        {
            float t = (float)i / steps;
            Vector2Int checkPos = new Vector2Int(
                Mathf.RoundToInt(myPos.x + diff.x * t),
                Mathf.RoundToInt(myPos.y + diff.y * t)
            );

            // 途中に壁（1以外）があれば視線が通らない
            if (map.GetTileAt(new Vector3Int(checkPos.x, checkPos.y, 0)) != 1)
                return false;
        }
        return true;
    }
}