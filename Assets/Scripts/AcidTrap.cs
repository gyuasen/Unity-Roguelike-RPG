using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AcidTrap : MonoBehaviour
{
    public Vector2Int gridPos;
    public int remainingTurns = 2; // あと何ターン残るか
    public int damage = 5;         // 踏んだ時のダメージ

    public void Tick()
    {
        remainingTurns--;
        if (remainingTurns <= 0) Destroy(gameObject); // ターン切れで消滅
    }
}