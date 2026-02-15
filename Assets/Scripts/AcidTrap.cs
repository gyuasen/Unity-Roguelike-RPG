using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AcidTrap : MonoBehaviour
{
    public Vector2Int gridPos;
    public int remainingTurns = 5; // あと何ターン残るか
    public int damage = 10;         // 踏んだ時のダメージ

    private void Start()
    {
        gridPos = new Vector2Int(Mathf.FloorToInt(transform.position.x), Mathf.FloorToInt(transform.position.y));
        // ★追加：生成時にリストへ登録
        CharactersManager.Instance.RegisterTrap(this);
    }

    private void OnDestroy()
    {
        // ★追加：消滅時にリストから解除
        if (CharactersManager.Instance != null)
            CharactersManager.Instance.UnregisterTrap(this);
    }
    public void Tick()
    {
        remainingTurns--;
        if (remainingTurns <= 0) Destroy(gameObject); // ターン切れで消滅
    }
}