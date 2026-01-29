using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening; // DOTweenを使用するために追加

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
                PlayerClickAction();
            }
        }
        else
        {
            // 敵のターン中はカーソルを非表示
            if (cursorVisual != null && cursorVisual.gameObject.activeSelf)
                cursorVisual.gameObject.SetActive(false);

            // 敵ターンの自動実行（isAiProcessingで一度だけ起動するように制御）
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

            Debug.Log($"{selectedCharacter.name} を選択しました。移動先を選んでください。");
        }
    }

    // --- Phase 2: 移動先を決定して移動させる ---
    void PlayerCharacterMoveSelectionAction()
    {
        Vector3 mouseWorldPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        Vector3Int cellPos3 = grid.WorldToCell(new Vector3(mouseWorldPos.x, mouseWorldPos.y, 0));
        Vector2Int targetPos = new Vector2Int(cellPos3.x, cellPos3.y);

        // --- 追加：クリックした場所に「別のキャラ」がいるかチェック ---
        Character clickedChar = charManager.GetCharacter(targetPos);

        if (clickedChar != null && !clickedChar.isEnemy)
        {
            // 別のキャラ（または同じキャラ）をクリックしたなら、そのキャラの選択に切り替える
            CancelSelection(); // 一旦今の選択をクリア

            selectedCharacter = clickedChar;
            selectedCharacter.SetSelected(true);
            currentMovableRange = highlighter.ShowRange(selectedCharacter.position, selectedCharacter.moveRange);

            // フェーズは MoveSelection のまま維持
            Debug.Log($"キャラ切り替え: {selectedCharacter.name} の移動範囲を表示中");
            return; // ここで終了
        }

        // 1. 移動範囲内であること
        // 2. マップデータ上で「床(1)」であること
        if (currentMovableRange.Contains(targetPos) && mapData.GetTileAt(cellPos3) == 1)
        {
            // ★修正ポイント：selectedCharacterを消す前に移動中キャラとして保持
            movingCharacter = selectedCharacter;
            movingCharacter.SetPosition(targetPos); // ここでDOTween移動が走る

            // 移動範囲の表示を消す
            highlighter.ClearRange();
            currentMovableRange.Clear();

            // 移動アニメーション待ちをしてからコマンドを表示
            StartCoroutine(WaitMoveAndShowUI());
        }
        else
        {
            // 範囲外をクリックした場合はキャンセルして選択フェーズに戻る
            Debug.Log("移動をキャンセルしました。");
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

        if (targetChar != null && targetChar != movingCharacter && targetChar.isEnemy)
        {
            // --- 攻撃実行 ---
            int damage = movingCharacter.AttackPower; // 攻撃側の攻撃力を取得
            targetChar.Damage(damage);               // 対象にダメージを与える
            Debug.Log($"{movingCharacter.name} の攻撃！ {targetChar.name} に {damage} ダメージ！");

            // 相手が倒れた場合、マネージャーからも削除する処理が必要
            if (targetChar.IsDead)
            {
                charManager.RemoveCharacter(targetPos);
            }
            // 攻撃演出やダメージ計算をここに書く

            FinishCharacterAction(); // 行動終了
        }
        else
        {
            // キャラがいない場所をクリックしたらコマンド選択に戻る（キャンセル）
            highlighter.ClearRange();
            if (actionCommandUi != null) actionCommandUi.Show(true);
            phase = Phase.PlayerCharacterCommandSelection;
        }
    }

    // --- Enemy Turn Logic (統合版コルーチン) ---
    IEnumerator EnemyTurnRoutine()
    {
        isAiProcessing = true;

        // --- ここで演出を実行 ---
        // yield return をつけることで、パネル演出（約2.4秒）が終わるまで待機します
        yield return StartCoroutine(phasePanelUi.PanelAnim("ENEMY TURN"));
        yield return new WaitForSeconds(0.8f);

        // 生きている敵のリストを取得
        List<Character> enemies = charManager.characters.FindAll(c => c != null && c.isEnemy && !c.IsDead);

        for (int i = 0; i < enemies.Count; i++)
        {
            selectedCharacter = enemies[i];
            selectedCharacter.SetSelected(true);
            yield return new WaitForSeconds(0.5f); // 思考する「間」

            Character target = FindNearestPlayer(selectedCharacter);
            if (target != null)
            {
                // 移動先を計算
                Vector2Int nextPos = CalculateBestMovePos(selectedCharacter, target.position);

                // 敵もDOTweenで移動
                selectedCharacter.SetPosition(nextPos);
                yield return new WaitForSeconds(0.4f); // 移動完了待ち

                // ★攻撃範囲を表示（例：射程1）
                highlighter.ShowAttackRange(selectedCharacter.position, 1);
                yield return new WaitForSeconds(0.4f);

                // 攻撃判定
                if (Vector2Int.Distance(selectedCharacter.position, target.position) <= 1.1f)
                {
                    target.Damage(selectedCharacter.AttackPower);
                    if (target.IsDead) charManager.RemoveCharacter(target.position);
                }
            }

            yield return new WaitForSeconds(0.4f);
            highlighter.ClearRange();
            selectedCharacter.SetSelected(false);
        }

        // 敵の全行動終了
        isAiProcessing = false;
        OnPlayerTurnEnd();
        // プレイヤーへ戻るか判断（ここではターン終了へ）
        phase = Phase.PlayerCharacterSelection;
        StartCoroutine(phasePanelUi.PanelAnim("PLAYER TURN"));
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
        HashSet<Vector2Int> reachable = highlighter.ShowRange(enemy.position, enemy.moveRange);
        highlighter.ClearRange();
        Vector2Int bestPos = enemy.position;
        float minDst = Vector2Int.Distance(enemy.position, targetPos);

        foreach (var pos in reachable)
        {
            if (charManager.GetCharacter(pos) != null && pos != enemy.position) continue;
            float dst = Vector2Int.Distance(pos, targetPos);
            if (dst < minDst) { minDst = dst; bestPos = pos; }
        }
        return bestPos;
    }

    // --- UI Events ---
    public void OnAttackButton()
    {
        Debug.Log("攻撃対象選択開始");
        if (actionCommandUi != null) actionCommandUi.Show(false); // コマンドメニューを隠す

        // ★攻撃範囲を表示（例：射程1）
        highlighter.ShowAttackRange(movingCharacter.position, 1);

        phase = Phase.PlayerCharacterTargetSelection;
    }

    public void OnWaitButton()
    {
        Debug.Log("待機選択");
        OnPlayerTurnEnd();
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
        if (movingCharacter != null) movingCharacter.SetSelected(false);
        movingCharacter = null;
        selectedCharacter = null;

        OnPlayerTurnEnd();
    }

    void CancelSelection()
    {
        if (selectedCharacter != null) selectedCharacter.SetSelected(false);
        highlighter.ClearRange();
        currentMovableRange.Clear();
        selectedCharacter = null;

        phase = Phase.PlayerCharacterSelection;
    }

    // 敵キャラ選択・移動（コルーチン側で統合処理しているため、フェーズ呼び出し用）
    void EnemyCharacterSelection() { }
    void EnemyCharacterMoveSelection() { }
}