using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class Cursor : MonoBehaviour
{
    private Grid grid;
    private Mapcreate mapData;
    private CharactersManager charManager; // キャラ管理クラスを追加
    private Character selectedCharacter;   // 現在選択中のキャラを保持
    private RangeHighlighter highlighter;
    private HashSet<Vector2Int> currentMovableRange = new HashSet<Vector2Int>();


    private void Start()
    {
        grid = Object.FindFirstObjectByType<Grid>();
        mapData = Object.FindFirstObjectByType<Mapcreate>();
        charManager = Object.FindFirstObjectByType<CharactersManager>();
        highlighter = Object.FindFirstObjectByType<RangeHighlighter>();
    }

    private void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            HandleClick();
        }
    }

    private void HandleClick()
    {
        Vector3 mouseWorldPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        mouseWorldPos.z = 0;

        if (grid == null || mapData == null || charManager == null) return;

        // 1. クリックしたセル座標を取得
        Vector3Int cellPos3 = grid.WorldToCell(mouseWorldPos);
        Vector2Int targetPos = new Vector2Int(cellPos3.x, cellPos3.y);

        // 2. カーソルを選択したマスへ移動
        transform.position = grid.GetCellCenterWorld(cellPos3);

        // 3. そのマスにキャラがいるか確認
        Character clickedChar = charManager.GetCharacter(targetPos);

        if (clickedChar != null)
        {
            // --- キャラ選択の処理 ---
            if (selectedCharacter != null) selectedCharacter.SetSelected(false); // 前の選択を解除

            selectedCharacter = clickedChar;
            selectedCharacter.SetSelected(true);
            Debug.Log($"キャラ「{selectedCharacter.name}」を選択しました。");

            // ★そのキャラの移動力を使って範囲を表示し、リストを保持する
            currentMovableRange = highlighter.ShowRange(selectedCharacter.position, selectedCharacter.moveRange);
        }
        else
        {
            // --- 移動またはただのクリックの処理 ---
            int tileType = mapData.GetTileAt(cellPos3);

            // ★移動制限の追加: currentMovableRange に含まれている場合のみ移動
            if (selectedCharacter != null && tileType == 1 && currentMovableRange.Contains(targetPos))
            {
                // キャラ選択中に床をクリックしたら移動
                Debug.Log($"{selectedCharacter.name} を {targetPos} へ移動させます。");
                selectedCharacter.SetPosition(targetPos);
                highlighter.ClearRange();
                currentMovableRange.Clear(); // リストを空にする
                // 移動したら選択を解除する場合（お好みで）
                selectedCharacter.SetSelected(false);
                selectedCharacter = null;
            }
            else if (selectedCharacter != null)
            {
                // 範囲外をクリックした場合は選択解除
                selectedCharacter.SetSelected(false);
                highlighter.ClearRange();
                currentMovableRange.Clear();
                selectedCharacter = null;
                Debug.Log($"タイル種別: {tileType} (0:壁/外, 1:床)");
            }
        }
    }
}

