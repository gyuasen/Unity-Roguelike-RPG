using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class GameManager : MonoBehaviour
{
    CharactersManager CM => CharactersManager.Instance;
    enum Phase { PlayerCharacterSelection, PlayerCharacterMoveSelection, PlayerCharacterCommandSelection, PlayerCharacterTargetSelection, EnemyTurn, EnemyInfoView }

    [SerializeField] Phase phase;
    [SerializeField] ActionCommandUi actionCommandUi;
    [SerializeField] PhasePanelUi phasePanelUi;
    public Mapcreate mapData;
    public RangeHighlighter highlighter;
    public Grid grid;
    public Transform cursorVisual;

    Character selectedCharacter;
    Character movingCharacter;
    HashSet<Vector2Int> currentMovableRange = new();
    bool hasMoved = false;
    bool isAiProcessing = false;

    void Start()
    {
        phase = Phase.PlayerCharacterSelection;
        // ここも yield return が使いたい場合は、Startを IEnumerator に変更するか、
        // 以下のように演出中は isAiProcessing を true にしておくと安全です
        StartCoroutine(InitialTurnStart());
    }

    IEnumerator InitialTurnStart()
    {
        isAiProcessing = true;
        yield return StartCoroutine(phasePanelUi.PanelAnim("PLAYER TURN"));
        isAiProcessing = false;
    }

    void Update()
    {
        if (phase == Phase.EnemyTurn && !isAiProcessing)
        {
            StartCoroutine(EnemyTurnRoutine());
            return;
        }

        UpdateCursorPosition();
        HandleEnemyHover();

        if (Input.GetMouseButtonDown(0))
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
            PlayerClickAction();
        }
    }

    // ★修正点：全ての判定を「マンハッタン距離」に統一（ひし形表示と一致させる）
    int GetDistance(Vector2Int a, Vector2Int b)
    {
        return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
    }

    // 敵にマウスを乗せた時のプレビュー
    void HandleEnemyHover()
    {
        if (phase != Phase.PlayerCharacterSelection) return;
        Vector2Int pos = GetMouseGridPos();
        Character c = CM.GetCharacter(pos);
        if (c != null && c.isEnemy)
        {
            highlighter.ShowRange(c.position, c.moveRange);
            highlighter.ShowCustomAttackRange(c); // カスタムパターンを優先表示
        }
        else
        {
            highlighter.ClearRange();
        }
    }

    IEnumerator EnemyTurnRoutine()
    {
        isAiProcessing = true;
        yield return StartCoroutine(phasePanelUi.PanelAnim("ENEMY TURN"));
        yield return new WaitForSeconds(0.8f);

        var enemies = CM.characters.FindAll(c => c != null && c.isEnemy && !c.IsDead);
        foreach (var e in enemies)
        {
            Character target = FindNearestPlayer(e);
            if (target == null) continue;

            // 1) 射程外なら移動を検討
            if (!e.CanAttack(target.position))
            {
                Vector2Int next = CalculateBestMovePos(e, target.position);
                List<Vector3> path = highlighter.GetPath(e.position, next);
                if (path.Count > 0)
                {
                    e.SetPosition(next); // 内部データの更新
                    yield return StartCoroutine(e.MoveRoutine(path)); // 見た目の移動が終わるまで待機
                }
            }

            // 2) 移動後（または元々）射程内なら攻撃
            if (e.CanAttack(target.position))
            {
                target.Damage(e.AttackPower);
                CM.RemoveDead();
            }
            // ★追加：行動が終わったら次の攻撃パターンへ切り替える
            e.RotatePattern();
            yield return new WaitForSeconds(0.2f);
        }
        isAiProcessing = false;
        phase = Phase.PlayerCharacterSelection;
        yield return StartCoroutine(phasePanelUi.PanelAnim("PLAYER TURN"));
    }

    // ★修正点：遠距離ユニットが「最大射程」を維持しようとするAI
    Vector2Int CalculateBestMovePos(Character enemy, Vector2Int target)
    {
        HashSet<Vector2Int> range = highlighter.ShowRange(enemy.position, enemy.moveRange);
        highlighter.ClearRange();
        Vector2Int best = enemy.position;
        float bestScore = float.MaxValue;

        foreach (var p in range)
        {
            if (CM.GetCharacter(p) != null && p != enemy.position) continue;

            int dist = GetDistance(p, target);
            float score;

            // ★修正：数値(attackRange)ではなく、実際の攻撃判定メソッド(CanAttack)を使用する
            // その地点 'p' に居ると仮定して判定
            Vector2Int originalPos = enemy.position;
            enemy.SetPosition(p); // 一時的に座標を移動
            bool canReach = enemy.CanAttack(target);
            enemy.SetPosition(originalPos); // 元に戻す

            if (canReach)
            {
                // 攻撃が届く場所なら高評価（さらに遠距離ユニットなら距離を保つ等の計算も可）
                score = dist * 0.1f;
            }
            else
            {
                // 届かないなら、とにかく近づく
                score = dist + 100;
            }

            if (score < bestScore) { bestScore = score; best = p; }
        }
        return best;
    }

    // --- プレイヤー操作ロジック ---
    public void OnAttackButton()
    {
        if (movingCharacter == null) return;
        actionCommandUi?.Show(false);
        highlighter.ShowCustomAttackRange(movingCharacter); // 自分のパターンを表示
        phase = Phase.PlayerCharacterTargetSelection;
    }

    public void OnWaitButton()
    {
        // 移動中などでなければ実行
        if (movingCharacter == null) return;

        // ★階段チェック：足元に階段があれば次の階層へ
        if (mapData != null && movingCharacter.position == mapData.StairsPos)
        {
            // DungeonManager経由で次階層を生成
            DungeonManager.Instance.NextFloor();
            return;
        }

        // 階段でない場合は、そのままターン終了処理へ
        FinishAction();
    }
    void SelectTarget()
    {
        Vector2Int pos = GetMouseGridPos();
        Character target = CM.GetCharacter(pos);
        // 敵が存在し、かつ自分の攻撃範囲内(CanAttack)であるか
        if (target != null && target.isEnemy && movingCharacter.CanAttack(pos))
        {
            int dmg = movingCharacter.AttackPower;
            target.Damage(movingCharacter.AttackPower);

            if (RunStats.Instance != null)
                RunStats.Instance.totalDamageDealt += dmg;
            CM.RemoveDead();
            FinishAction();
        }
        else
        {
            CancelSelection();
        }
    }

    // --- 以下、座標計算等の共通メソッド ---
    void PlayerClickAction()
    {
        switch (phase)
        {
            case Phase.PlayerCharacterSelection: SelectCharacter(); break;
            case Phase.EnemyInfoView: CancelSelection(); break;
            case Phase.PlayerCharacterMoveSelection: SelectMove(); break;
            case Phase.PlayerCharacterTargetSelection: SelectTarget(); break;
        }
    }

    void UpdateCursorPosition()
    {
        if (cursorVisual == null || grid == null) return;
        Vector3 mouseWorld = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        Vector3Int cell = grid.WorldToCell(mouseWorld);
        Vector3 pos = grid.GetCellCenterWorld(cell);
        pos.z = -1f;
        cursorVisual.position = pos;
    }

    Vector2Int GetMouseGridPos()
    {
        Vector3 mouseWorld = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        Vector3Int cell = grid.WorldToCell(mouseWorld);
        return new Vector2Int(cell.x, cell.y);
    }

    void SelectCharacter()
    {
        Vector2Int pos = GetMouseGridPos();
        Character c = CM.GetCharacter(pos);
        if (c == null) return;
        if (!c.isEnemy)
        {
            selectedCharacter = c; movingCharacter = c;
            c.SetSelected(true); hasMoved = false;
            currentMovableRange = highlighter.ShowRange(c.position, c.moveRange);
            phase = Phase.PlayerCharacterMoveSelection;
            actionCommandUi?.Show(true);
        }
        else
        {
            highlighter.ShowRange(c.position, c.moveRange);
            highlighter.ShowCustomAttackRange(c);
            c.SetSelected(true); selectedCharacter = c;
            phase = Phase.EnemyInfoView;
        }
    }

    void SelectMove()
    {
        // 選択中のキャラがいなければキャンセル
        if (selectedCharacter == null)
        {
            CancelSelection();
            return;
        }

        Vector2Int pos = GetMouseGridPos();

        // 1. 足元（現在地）をクリックした場合は、移動演出なしでコマンド選択へ
        if (pos == selectedCharacter.position)
        {
            hasMoved = true;
            highlighter.ClearRange();
            currentMovableRange.Clear();
            StartCoroutine(WaitMove()); // コマンドUI表示へ
            return;
        }


        // 2. 移動可能範囲内か、および床があるかのチェック
        if (!currentMovableRange.Contains(pos) || mapData.GetTileAt(new Vector3Int(pos.x, pos.y, 0)) != 1)
        {
            CancelSelection();
            return;
        }

        // 3. 他のキャラクターがいないかチェック
        Character occupant = CM.GetCharacter(pos);
        if (occupant != null)
        {
            Debug.Log($"{occupant.name} がいるので移動できません");
            return; // 他人がいるマスには止まれない
        }

        // --- ここから経路移動の実行 ---

        // 経路計算（RangeHighlighterのBFSを利用して最短ルートを取得）
        List<Vector3> path = highlighter.GetPath(selectedCharacter.position, pos);

        if (path != null && path.Count > 0)
        {
            // 内部データの座標を先に目的地へ更新
            movingCharacter.SetPosition(pos);
            hasMoved = true;

            // 見た目の移動演出（1マスずつ進む）を開始
            StartCoroutine(MoveVisualRoutine(path));
        }
        else
        {
            // 経路が見つからない場合（孤立したマスなど）
            CancelSelection();
        }
    }

    // 見た目の移動演出を制御するコルーチン
    IEnumerator MoveVisualRoutine(List<Vector3> path)
    {
        // 移動中はクリックなどを防ぐためにフラグを立てる
        isAiProcessing = true;
        highlighter.ClearRange();
        currentMovableRange.Clear();
        actionCommandUi?.Show(false);

        // キャラクター側の移動コルーチンを実行し、完了を待つ
        yield return StartCoroutine(movingCharacter.MoveRoutine(path));

        isAiProcessing = false;

        // 移動が終わったらコマンド選択フェーズへ移行
        phase = Phase.PlayerCharacterCommandSelection;
        actionCommandUi?.Show(true);
    }

    IEnumerator WaitMove()
    {
        phase = Phase.PlayerCharacterCommandSelection;
        yield return new WaitForSeconds(0.35f);
        actionCommandUi?.Show(true);
    }

    void FinishAction()
    {
        hasMoved = false; // ★追加：次のキャラのためにフラグをリセット
        highlighter.ClearRange();
        selectedCharacter?.SetSelected(false);
        selectedCharacter = null;
        movingCharacter = null;

        actionCommandUi?.Show(false);
        phase = Phase.EnemyTurn;
    }

    void CancelSelection()
    {
        // 1. もし移動済み（hasMoved = true）なら、キャラ選択に戻してはいけない
        if (hasMoved)
        {
            // 攻撃範囲などの表示だけ消して、コマンド選択（攻撃/待機）に戻す
            highlighter.ClearRange();
            phase = Phase.PlayerCharacterCommandSelection;
            actionCommandUi?.Show(true); // コマンドUIを再表示
            return;
        }

        // --- 以下、移動していない場合の通常のキャンセル処理 ---
        selectedCharacter?.SetSelected(false);
        selectedCharacter = null;
        movingCharacter = null;

        highlighter.ClearRange();
        if (currentMovableRange != null) currentMovableRange.Clear();

        actionCommandUi?.Show(false);
        phase = Phase.PlayerCharacterSelection;
    }

    public void ResetPhaseForNextFloor()
    {
        phase = Phase.PlayerCharacterSelection;
        isAiProcessing = false;

        selectedCharacter = null;
        movingCharacter = null;

        actionCommandUi?.Show(false);
        highlighter.ClearRange();

        // 「PLAYER TURN」の演出を再実行
        if (phasePanelUi != null)
        {
            StartCoroutine(phasePanelUi.PanelAnim("PLAYER TURN"));
        }
    }

    Character FindNearestPlayer(Character enemy)
    {
        Character nearest = null; float min = float.MaxValue;
        foreach (var c in CM.characters)
        {
            if (c != null && !c.isEnemy && !c.IsDead)
            {
                float d = GetDistance(enemy.position, c.position);
                if (d < min) { min = d; nearest = c; }
            }
        }
        return nearest;
    }
}