using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening; // DOTweenを使用するために追加
using UnityEngine.EventSystems;

public class GameManager : MonoBehaviour
{
    enum Phase
    {
        PlayerCharacterSelection,     // 1. キャラ選択待ち
        PlayerCharacterMoveSelection, // 2. 移動先選択待ち
        PlayerCharacterCommandSelection,// 3. コマンド選択
        PlayerCharacterTargetSelection,// 4. 攻撃対象選択
        EnemyCharacterSelection,      // 5. 敵フェーズ（拡張用）
        EnemyCharacterMoveSelection,
    }

    [SerializeField] Phase phase;
    [SerializeField] ActionCommandUi actionCommandUi;
    [SerializeField] PhasePanelUi phasePanelUi;

    [Header("References")]
    public Mapcreate mapData;
    public CharactersManager charManager;
    public RangeHighlighter highlighter;
    public Grid grid;

    [Header("Cursor Settings")]
    public Transform cursorVisual; // ヒエラルキーのCursorオブジェクトをドラッグ＆ドロップ
    private Character selectedCharacter;
    private Character movingCharacter; // 移動したキャラを一時保持（コマンド選択～攻撃用）
    private HashSet<Vector2Int> currentMovableRange = new HashSet<Vector2Int>();

    private bool isAiProcessing = false; // AIが二重に動かないためのフラグ

    private void Start()
    {
        // 起動時はキャラ選択フェーズから
        phase = Phase.PlayerCharacterSelection;
        if (actionCommandUi != null) actionCommandUi.Show(false);
        if (cursorVisual != null) cursorVisual.gameObject.SetActive(true);
        StartCoroutine(phasePanelUi.PanelAnim("PLAYER TURN"));
    }

    private void Update()
    {
        // プレイヤーのターンに関連するフェーズか判定
        bool isPlayerTurn = (phase == Phase.PlayerCharacterSelection ||
                             phase == Phase.PlayerCharacterMoveSelection ||
                             phase == Phase.PlayerCharacterTargetSelection ||
                             phase == Phase.PlayerCharacterCommandSelection);

        if (isPlayerTurn)
        {
            // 自分のターンだけカーソル表示
            if (cursorVisual != null && !cursorVisual.gameObject.activeSelf)
                cursorVisual.gameObject.SetActive(true);

            // マウスの位置を常に追いかける（クリックしなくてもマス目に吸い付く）
            UpdateCursorPosition();

            // 左クリックされたら実行
            if (Input.GetMouseButtonDown(0))
            {
                // ★追加：マウスがUI（ボタンなど）の上にあるなら、地面のクリック処理(PlayerClickAction)をさせない
                if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                {
                    return; // 処理をここで打ち切り
                }

                PlayerClickAction();
            }
        }
        else
        {
            if (cursorVisual != null && cursorVisual.gameObject.activeSelf)
                cursorVisual.gameObject.SetActive(false);

            if (phase == Phase.EnemyCharacterSelection && !isAiProcessing)
            {
                StartCoroutine(EnemyTurnRoutine());
            }
        }
    }

    void UpdateCursorPosition()
    {
        if (cursorVisual == null) return;

        Vector3 mouseWorldPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        Vector3Int cellPos3 = grid.WorldToCell(new Vector3(mouseWorldPos.x, mouseWorldPos.y, 0));

        // Z座標を-1.0fにしてタイルの手前に表示
        Vector3 targetPos = grid.GetCellCenterWorld(cellPos3);
        targetPos.z = -1.0f;
        cursorVisual.position = targetPos;
    }

    void PlayerClickAction()
    {
        Vector3 mouseWorldPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        Vector3Int cellPos3 = grid.WorldToCell(new Vector3(mouseWorldPos.x, mouseWorldPos.y, 0));

        // ★追加：クリックした瞬間にカーソルの見た目をそのマスの中心へ移動
        if (cursorVisual != null)
        {
            Vector3 targetPos = grid.GetCellCenterWorld(cellPos3);
            targetPos.z = -1.0f;
            cursorVisual.position = targetPos;
        }

        switch (phase)
        {
            case Phase.PlayerCharacterSelection:
                PlayerCharacterSelectionAction();
                break;
            case Phase.PlayerCharacterMoveSelection:
                PlayerCharacterMoveSelectionAction();
                break;
            case Phase.PlayerCharacterTargetSelection:
                PlayerCharacterTargetSelectionAction();
                break;
        }
    }

    // --- Phase 1: キャラを選択して範囲を表示する ---
    void PlayerCharacterSelectionAction()
    {
        // クリックした座標をセル座標に変換
        Vector3 mouseWorldPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        Vector3Int cellPos3 = grid.WorldToCell(new Vector3(mouseWorldPos.x, mouseWorldPos.y, 0));
        Vector2Int targetPos = new Vector2Int(cellPos3.x, cellPos3.y);

        // そのマスにキャラがいるかマネージャーに聞く
        Character clickedChar = charManager.GetCharacter(targetPos);

        if (clickedChar != null && !clickedChar.isEnemy) // 味方のみ選択
        {
            // キャラの選択状態を更新
            selectedCharacter = clickedChar;
            selectedCharacter.SetSelected(true);


            // ★移動範囲を表示し、その座標リストを保持する
            // Characterクラスに moveRange 変数があることが前提です
            currentMovableRange = highlighter.ShowRange(selectedCharacter.position, selectedCharacter.moveRange);

            // ★フェーズを「移動選択」へ切り替える
            phase = Phase.PlayerCharacterMoveSelection;
            // ★追加：移動先選択中でも「待機」ボタンなどを押せるようにUIを出す
            if (actionCommandUi != null) actionCommandUi.Show(true);

            Debug.Log($"{selectedCharacter.name} を選択しました。移動先を選ぶか、待機を押してください。");
        }
    }

    // --- Phase 2: 移動先を決定して移動させる ---
    void PlayerCharacterMoveSelectionAction()
    {
        Vector3 mouseWorldPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        Vector3Int cellPos3 = grid.WorldToCell(new Vector3(mouseWorldPos.x, mouseWorldPos.y, 0));
        Vector2Int targetPos = new Vector2Int(cellPos3.x, cellPos3.y);

        // クリックしたマスに誰かいるか確認
        Character clickedChar = charManager.GetCharacter(targetPos);

        // 1. 自分以外の「味方」をクリックした場合はキャラ切り替え（今の仕様を維持）
        if (clickedChar != null && !clickedChar.isEnemy && clickedChar != selectedCharacter)
        {
            CancelSelection();
            selectedCharacter = clickedChar;
            selectedCharacter.SetSelected(true);
            currentMovableRange = highlighter.ShowRange(selectedCharacter.position, selectedCharacter.moveRange);
            return;
        }

        // 2. 移動判定
        // 移動範囲内であること、かつマップが床(1)であること
        if ((currentMovableRange.Contains(targetPos) || targetPos == selectedCharacter.position)
            && mapData.GetTileAt(cellPos3) == 1)
        {
            // ★修正ポイント：移動先に「自分以外の誰か(敵含む)」がいたら移動させない
            if (clickedChar != null && clickedChar != selectedCharacter)
            {
                Debug.Log("そのマスには他のキャラクターがいるため移動できません。");
                return; // 処理を中断（キャンセルせず、移動先を選び直させる）
            }

            // 誰もいなければ移動実行
            movingCharacter = selectedCharacter;
            movingCharacter.SetPosition(targetPos);

            highlighter.ClearRange();
            currentMovableRange.Clear();

            StartCoroutine(WaitMoveAndShowUI());
        }
        else
        {
            // 範囲外ならキャンセル
            Debug.Log("移動をキャンセルしました");
            CancelSelection();
        }
    }

    // 移動待ち用コルーチン
    IEnumerator WaitMoveAndShowUI()
    {
        phase = Phase.EnemyCharacterMoveSelection; // 一時的に操作をロック
        yield return new WaitForSeconds(0.35f);     // DOTweenの移動時間分待機

        // 次のフェーズへ
        phase = Phase.PlayerCharacterCommandSelection;
        // コマンドの表示
        if (actionCommandUi != null) actionCommandUi.Show(true);
    }

    // --- Phase 3: プレイヤーが敵に攻撃 ---
    void PlayerCharacterTargetSelectionAction()
    {
        Vector3 mouseWorldPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        Vector3Int cellPos3 = grid.WorldToCell(new Vector3(mouseWorldPos.x, mouseWorldPos.y, 0));
        Vector2Int targetPos = new Vector2Int(cellPos3.x, cellPos3.y);

        Character targetChar = charManager.GetCharacter(targetPos);

        // 敵を正しくクリックした場合
        if (targetChar != null && targetChar != movingCharacter && targetChar.isEnemy)
        {
            targetChar.Damage(movingCharacter.AttackPower);
            if (targetChar.IsDead) charManager.RemoveCharacter(targetPos);

            FinishCharacterAction(); // 行動終了
        }
        else
        {
            // ★修正：敵がいない場所をクリックしたら「移動選択」の状態に戻す
            Debug.Log("攻撃をキャンセルして移動選択に戻ります");

            highlighter.ClearRange(); // 赤い範囲を消す

            // 移動範囲（青）を再表示する
            currentMovableRange = highlighter.ShowRange(movingCharacter.position, movingCharacter.moveRange);

            // コマンドUIを再表示し、フェーズを戻す
            if (actionCommandUi != null) actionCommandUi.Show(true);
            phase = Phase.PlayerCharacterMoveSelection;

            // movingCharacter はそのまま（再選択の基準にするため）
        }
    }
    // --- Enemy Turn Logic (統合版コルーチン) ---
    IEnumerator EnemyTurnRoutine()
    {
        isAiProcessing = true;

        // パネル演出待ち（少し短縮）
        yield return StartCoroutine(phasePanelUi.PanelAnim("ENEMY TURN"));
        yield return new WaitForSeconds(0.3f); // 0.8fから短縮

        List<Character> enemies = charManager.characters.FindAll(c => c != null && c.isEnemy && !c.IsDead);

        for (int i = 0; i < enemies.Count; i++)
        {
            selectedCharacter = enemies[i];
            selectedCharacter.SetSelected(true);
            yield return new WaitForSeconds(0.2f); // 思考の間を0.5fから短縮

            Character target = FindNearestPlayer(selectedCharacter);
            if (target != null)
            {
                Vector2Int nextPos = CalculateBestMovePos(selectedCharacter, target.position);

                // 移動アニメーション
                selectedCharacter.SetPosition(nextPos);
                yield return new WaitForSeconds(0.25f); // 0.4fから短縮

                // 攻撃範囲表示（一瞬見せる程度に変更）
                highlighter.ShowAttackRange(selectedCharacter.position, 1);
                yield return new WaitForSeconds(0.2f); // 0.4fから短縮

                // 攻撃判定
                if (Vector2Int.Distance(selectedCharacter.position, target.position) <= 1.1f)
                {
                    // 演出を待たずに即座にダメージ計算を実行
                    target.Damage(selectedCharacter.AttackPower);

                    if (target.IsDead)
                    {
                        charManager.RemoveCharacter(target.position);
                    }

                    // 被弾演出（赤くなる揺れ）の時間を少しだけ考慮して待機
                    yield return new WaitForSeconds(0.2f);
                }
            }

            yield return new WaitForSeconds(0.1f); // キャラ間の待機を0.4fから短縮
            highlighter.ClearRange();
            selectedCharacter.SetSelected(false);
        }

        isAiProcessing = false;
        OnPlayerTurnEnd();
        phase = Phase.PlayerCharacterSelection;

        // 次のターンのパネル表示
        yield return StartCoroutine(phasePanelUi.PanelAnim("PLAYER TURN"));
    }

    // --- Helper Methods ---
    Character FindNearestPlayer(Character enemy)
    {
        Character nearest = null;
        float minDst = float.MaxValue;
        foreach (var c in charManager.characters)
        {
            if (c != null && !c.isEnemy && !c.IsDead)
            {
                float dst = Vector2Int.Distance(enemy.position, c.position);
                if (dst < minDst) { minDst = dst; nearest = c; }
            }
        }
        return nearest;
    }

    Vector2Int CalculateBestMovePos(Character enemy, Vector2Int targetPos)
    {
        // 1. 今の敵の移動力(moveRange)で実際に行ける全マスを取得（壁・他キャラ回避済み）
        HashSet<Vector2Int> reachable = highlighter.ShowRange(enemy.position, enemy.moveRange);
        highlighter.ClearRange();

        Vector2Int bestPos = enemy.position;
        float minStepCount = float.MaxValue; // 最短の「歩数」を保持

        // 2. 「実際に行けるマス」の中から、ターゲットへの【壁を避けた最短ルート】が最も近いマスを探す
        foreach (var pos in reachable)
        {
            // 他のキャラが既にいるマスは着地不可（自分自身はOK）
            var occupant = charManager.GetCharacter(pos);
            if (occupant != null && pos != enemy.position) continue;

            // 【ここが重要】直線距離(Vector2.Distance)ではなく、
            // RangeHighlighterで作ったGetPath(経路探索)を使って「壁を避けた歩数」を数える
            List<Vector3> path = highlighter.GetPath(pos, targetPos);

            // ターゲットにたどり着くルートが見つかった場合
            if (path != null && path.Count > 0)
            {
                if (path.Count < minStepCount)
                {
                    minStepCount = path.Count;
                    bestPos = pos;
                }
            }
            else
            {
                // ルートが見つからない（壁で孤立している）場合は、
                // 補助的に直線距離が近い方へ向かう（念のための処理）
                float d = Vector2Int.Distance(pos, targetPos);
                if (d < minStepCount) { minStepCount = d; bestPos = pos; }
            }
        }
        return bestPos;
    }

    // --- UI Events ---
    public void OnAttackButton()
    {
        // 現在操作中のキャラを特定
        Character activeChar = (movingCharacter != null) ? movingCharacter : selectedCharacter;
        if (activeChar == null) return;

        // ★重要：ここで一旦 movingCharacter に確保（この位置で行動することを仮定）
        movingCharacter = activeChar;

        if (actionCommandUi != null) actionCommandUi.Show(false);

        // 攻撃範囲を表示（射程1）
        highlighter.ShowAttackRange(movingCharacter.position, 1);
        phase = Phase.PlayerCharacterTargetSelection;
    }

    public void OnWaitButton()
    {
        // 移動前なら selectedCharacter、移動後なら movingCharacter を使う
        Character activeChar = (movingCharacter != null) ? movingCharacter : selectedCharacter;

        if (activeChar == null) return;

        Debug.Log($"{activeChar.name} が待機しました");

        // 変数を同期させてから終了処理へ
        movingCharacter = activeChar;

        if (actionCommandUi != null) actionCommandUi.Show(false);
        highlighter.ClearRange();

        FinishCharacterAction();
    }

    void OnPlayerTurnEnd()
    {
        Debug.Log("敵のターン");
        phase = Phase.EnemyCharacterSelection;
        // 相手のターンなのでコマンド非表示
        if (actionCommandUi != null) actionCommandUi.Show(false);
    }

    void FinishCharacterAction()
    {
        highlighter.ClearRange();

        // 階段判定
        if (movingCharacter != null)
        {
            Vector3Int cellPos = new Vector3Int(movingCharacter.position.x, movingCharacter.position.y, 0);
            if (mapData.tilemap.GetTile(cellPos) == mapData.stairTile)
            {
                movingCharacter.SetSelected(false);
                DungeonManager.Instance.NextFloor();
                return; // 以降のターン処理を中断してリロード
            }
            movingCharacter.SetSelected(false);
        }

        if (selectedCharacter != null) selectedCharacter.SetSelected(false);
        movingCharacter = null;
        selectedCharacter = null;
        OnPlayerTurnEnd();
    }

    void CancelSelection()
    {
        // ★キャンセル時も確実に白に戻す
        if (selectedCharacter != null) selectedCharacter.SetSelected(false);
        if (movingCharacter != null) movingCharacter.SetSelected(false);

        highlighter.ClearRange();
        currentMovableRange.Clear();
        selectedCharacter = null;
        movingCharacter = null;

        // ★追加：UIも隠す
        if (actionCommandUi != null) actionCommandUi.Show(false);

        phase = Phase.PlayerCharacterSelection;
    }

    // 敵キャラ選択・移動（コルーチン側で統合処理しているため、フェーズ呼び出し用）
    void EnemyCharacterSelection() { }
    void EnemyCharacterMoveSelection() { }

    public void ResetPhaseForNextFloor()
    {
        phase = Phase.PlayerCharacterSelection;
        isAiProcessing = false;
        selectedCharacter = null;
        movingCharacter = null;

        if (actionCommandUi != null) actionCommandUi.Show(false);
        if (highlighter != null) highlighter.ClearRange();

        // 階層移動後に再度パネルを出す
        if (phasePanelUi != null) StartCoroutine(phasePanelUi.PanelAnim("PLAYER TURN"));
    }
}