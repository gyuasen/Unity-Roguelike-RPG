using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class GameManager : MonoBehaviour
{
    CharactersManager CM => CharactersManager.Instance;

    enum Phase
    {
        PlayerCharacterSelection,
        PlayerCharacterMoveSelection,
        PlayerCharacterCommandSelection,
        PlayerCharacterTargetSelection,
        EnemyTurn,
        EnemyInfoView // ★追加: 敵の情報を見ているフェーズ
    }

    [SerializeField] Phase phase;
    [SerializeField] ActionCommandUi actionCommandUi;
    [SerializeField] PhasePanelUi phasePanelUi;

    [Header("References")]
    public Mapcreate mapData;
    public RangeHighlighter highlighter;
    public Grid grid;

    [Header("Cursor")]
    public Transform cursorVisual;

    Character selectedCharacter;
    Character movingCharacter;
    HashSet<Vector2Int> currentMovableRange = new();
    bool hasMoved = false; // ★追加：移動済みフラグ

    bool isAiProcessing = false;

    void Start()
    {
        phase = Phase.PlayerCharacterSelection;
        actionCommandUi?.Show(false);
        cursorVisual?.gameObject.SetActive(true);
        StartCoroutine(phasePanelUi.PanelAnim("PLAYER TURN"));
    }

    void Update()
    {
        bool isPlayerTurn =
            phase == Phase.PlayerCharacterSelection ||
            phase == Phase.PlayerCharacterMoveSelection ||
            phase == Phase.PlayerCharacterCommandSelection ||
            phase == Phase.PlayerCharacterTargetSelection;

        if (isPlayerTurn)
        {
            if (cursorVisual != null) cursorVisual.gameObject.SetActive(true);
            UpdateCursorPosition();

            // ★追加：敵ホバー時の範囲表示
            HandleEnemyHover();

            if (Input.GetMouseButtonDown(0))
            {
                if (EventSystem.current != null &&
                    EventSystem.current.IsPointerOverGameObject())
                    return;

                PlayerClickAction();
            }
        }
        else
        {
            if (cursorVisual != null) cursorVisual.gameObject.SetActive(false);

            if (phase == Phase.EnemyTurn && !isAiProcessing)
                StartCoroutine(EnemyTurnRoutine());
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

    void PlayerClickAction()
    {
        switch (phase)
        {
            case Phase.PlayerCharacterSelection:
                SelectCharacter();
                break;
            case Phase.EnemyInfoView: // ★追加: 敵表示中にもう一度クリックしたらキャンセル
                CancelSelection();
                break;
            case Phase.PlayerCharacterMoveSelection:
                SelectMove();
                break;
            case Phase.PlayerCharacterTargetSelection:
                SelectTarget();
                break;
        }
    }

    void SelectCharacter()
    {
        Vector2Int pos = GetMouseGridPos();
        Character c = CM.GetCharacter(pos);

        if (c != null)
        {
            if (!c.isEnemy)
            {
                // --- プレイヤー選択（既存通り） ---
                selectedCharacter = c;
                movingCharacter = c;
                selectedCharacter.SetSelected(true);
                hasMoved = false;
                currentMovableRange = highlighter.ShowRange(c.position, c.moveRange);
                phase = Phase.PlayerCharacterMoveSelection;
                actionCommandUi?.Show(true);
            }
            else
            {
                // --- ★追加: 敵を選択した時の処理 ---
                highlighter.ClearRange();
                // 移動範囲を表示
                highlighter.ShowRange(c.position, c.moveRange);
                // 攻撃範囲（赤）を重ねて表示
                // ※RangeHighlighter.cs の ShowAttackRange 内にある ClearRange() を消しておく必要があります
                highlighter.ShowAttackRange(c.position, 1);

                c.SetSelected(true);
                selectedCharacter = c; // 敵を選択中として保持
                phase = Phase.EnemyInfoView;
            }
        }
    }
    void SelectMove()
    {
        if (selectedCharacter == null)
        {
            CancelSelection();
            return;
        }

        Vector2Int pos = GetMouseGridPos();

        // ★足元（自分の現在地）をクリックした場合は、移動せずそのままコマンド選択へ
        if (pos == selectedCharacter.position)
        {
            hasMoved = true;
            highlighter.ClearRange();
            currentMovableRange.Clear();
            StartCoroutine(WaitMove());
            return;
        }

        // --- ここから移動先(自分以外)の判定 ---

        // 1. 床判定（マップデータに基づく）
        if (mapData.GetTileAt(new Vector3Int(pos.x, pos.y, 0)) != 1)
        {
            // 範囲外をクリックした場合は選択をキャンセルして初期状態に戻す
            CancelSelection();
            return;
        }

        // 2. 移動範囲判定（BFSで算出した範囲に含まれるか）
        if (!currentMovableRange.Contains(pos))
        {
            CancelSelection();
            return;
        }

        // 3. ★修正：他キャラがいたら不可（自分自身ではない ＝ 他の誰かがいる）
        Character occupant = CM.GetCharacter(pos);
        if (occupant != null)
        {
            // 自分以外の誰かがいる場合は移動を受け付けない
            Debug.Log($"{occupant.name} がいるので移動できません");
            return;
        }

        // 全てのチェックを通過したら移動実行
        movingCharacter = selectedCharacter;
        movingCharacter.SetPosition(pos);
        hasMoved = true;

        highlighter.ClearRange();
        currentMovableRange.Clear();

        StartCoroutine(WaitMove());
    }

    IEnumerator WaitMove()
    {
        phase = Phase.PlayerCharacterCommandSelection;
        yield return new WaitForSeconds(0.35f);
        actionCommandUi?.Show(true);
    }

    void SelectTarget()
    {
        if (movingCharacter == null) { CancelSelection(); return; }

        Vector2Int pos = GetMouseGridPos();
        Character target = CM.GetCharacter(pos);

        if (target != null && target.isEnemy)
        {
            var attackerStatus = movingCharacter != null ? movingCharacter.GetComponent<PlayerStatus>() : null;
            var targetStatus = target != null ? target.GetComponent<PlayerStatus>() : null;

            int atk = movingCharacter.AttackPower;

            // 攻撃側がPlayerStatus持ってる時だけCRIT使う（敵は0）
            float critRate = attackerStatus != null ? attackerStatus.CriticalRate : 0f;
            float critDmg = attackerStatus != null ? attackerStatus.CriticalDamage : 0f;

            // ★A方針：ターゲットがPlayerStatusを持つ場合だけDEF/CRIT計算
            if (targetStatus != null)
            {
                bool isCrit;
                int finalDamage = targetStatus.CalculateDamageTaken(atk, critRate, critDmg, out isCrit);
                target.Damage(finalDamage);
            }
            else
            {
                target.Damage(atk);
            }


            CM.RemoveDead();
            FinishAction();
        }
        else
        {
            highlighter.ClearRange();

            // ★修正：フラグで判定。まだ移動していない場合のみ移動選択へ戻す
            if (!hasMoved)
            {
                currentMovableRange = highlighter.ShowRange(movingCharacter.position, movingCharacter.moveRange);
                phase = Phase.PlayerCharacterMoveSelection;
                actionCommandUi?.Show(true);
            }
            else
            {
                // 移動済みの場合は、コマンドUIだけ出して待機か攻撃を選ばせる
                phase = Phase.PlayerCharacterCommandSelection;
                actionCommandUi?.Show(true);
            }
        }
    }

    IEnumerator EnemyTurnRoutine()
    {
        isAiProcessing = true;

        yield return StartCoroutine(phasePanelUi.PanelAnim("ENEMY TURN"));
        yield return new WaitForSeconds(0.3f);

        var enemies = CM.characters.FindAll(c => c != null && c.isEnemy && !c.IsDead);

        foreach (var e in enemies)
        {
            Character target = FindNearestPlayer(e);
            if (target == null) continue;

            // ★修正点1: 移動前に射程内かチェック（Distanceを使用）
            if (GetDistance(e.position, target.position) <= e.attackRange)
            {
                var attackerStatus = e != null ? e.GetComponent<PlayerStatus>() : null;
                var targetStatus = target != null ? target.GetComponent<PlayerStatus>() : null;

                int atk = e.AttackPower;
                float critRate = attackerStatus != null ? attackerStatus.CriticalRate : 0f;
                float critDmg = attackerStatus != null ? attackerStatus.CriticalDamage : 0f;

                if (targetStatus != null)
                {
                    bool isCrit;
                    int finalDamage = targetStatus.CalculateDamageTaken(atk, critRate, critDmg, out isCrit);
                    target.Damage(finalDamage); // ←ここでプレイヤー側TakeDamageに入る
                }
                else
                {
                    target.Damage(atk);
                }

                CM.RemoveDead();
                yield return new WaitForSeconds(0.2f);
                continue;
            }

            Vector2Int next = CalculateBestMovePos(e, target.position);
            e.SetPosition(next);

            // Tween(0.3s)に合わせて少し待つ（移動が見た目上完了してから判定）
            yield return new WaitForSeconds(0.35f);

            // ★修正点2: 移動後に射程内かチェック
            if (GetDistance(e.position, target.position) <= e.attackRange)
            {
                var attackerStatus = e != null ? e.GetComponent<PlayerStatus>() : null;
                var targetStatus = target != null ? target.GetComponent<PlayerStatus>() : null;

                int atk = e.AttackPower;
                float critRate = attackerStatus != null ? attackerStatus.CriticalRate : 0f;
                float critDmg = attackerStatus != null ? attackerStatus.CriticalDamage : 0f;

                if (targetStatus != null)
                {
                    bool isCrit;
                    int finalDamage = targetStatus.CalculateDamageTaken(atk, critRate, critDmg, out isCrit);
                    target.Damage(finalDamage); // ←ここでプレイヤー側TakeDamageに入る
                }
                else
                {
                    target.Damage(atk);
                }

                CM.RemoveDead();
            }

            yield return new WaitForSeconds(0.2f);
        }

        isAiProcessing = false;
        phase = Phase.PlayerCharacterSelection;
        yield return StartCoroutine(phasePanelUi.PanelAnim("PLAYER TURN"));
    }

    // ★追加: 距離計算用のヘルパー
    int GetDistance(Vector2Int a, Vector2Int b)
    {
        // マンハッタン距離（上下左右のみ）ならこれ
        return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);

        // チェビシェフ距離（斜めも1歩なら）
        //return Mathf.Max(Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y));
    }

    Character FindNearestPlayer(Character enemy)
    {
        Character nearest = null;
        float min = float.MaxValue;

        foreach (var c in CM.characters)
        {
            if (c != null && !c.isEnemy && !c.IsDead)
            {
                float d = Vector2Int.Distance(enemy.position, c.position);
                if (d < min)
                {
                    min = d;
                    nearest = c;
                }
            }
        }
        return nearest;
    }

    Vector2Int CalculateBestMovePos(Character enemy, Vector2Int target)
    {
        HashSet<Vector2Int> range = highlighter.ShowRange(enemy.position, enemy.moveRange);
        highlighter.ClearRange();

        Vector2Int best = enemy.position;

        // 距離の評価値を「理想の距離」との差で決める
        float bestScore = float.MaxValue;

        foreach (var p in range)
        {
            // 目的地に他キャラがいたら除外（自分の現在地はOK）
            if (CharactersManager.Instance.GetCharacter(p) != null && p != enemy.position) continue;

            int distToTarget = GetDistance(p, target);

            float score;
            if (distToTarget <= enemy.attackRange)
            {
                // --- 射程内の場合 ---
                // 射程内なら、できるだけ遠く（最大射程付近）にいたい
                // スコア = |現在の距離 - 最大射程| (0に近いほど良い)
                score = Mathf.Abs(distToTarget - enemy.attackRange);
            }
            else
            {
                // --- 射程外の場合 ---
                // まだ届かないなら、とりあえず一番近づく
                // 射程内に入った時のスコアより悪くなるように下限を底上げする
                score = distToTarget + 100;
            }

            if (score < bestScore)
            {
                bestScore = score;
                best = p;
            }
        }
        return best;
    }

    void FinishAction()
    {
        highlighter.ClearRange();
        selectedCharacter?.SetSelected(false);

        movingCharacter = null;
        selectedCharacter = null;

        actionCommandUi?.Show(false);
        phase = Phase.EnemyTurn;
    }

    void CancelSelection()
    {
        selectedCharacter?.SetSelected(false);
        movingCharacter?.SetSelected(false);

        selectedCharacter = null;
        movingCharacter = null;

        highlighter.ClearRange();
        currentMovableRange.Clear();

        actionCommandUi?.Show(false);
        phase = Phase.PlayerCharacterSelection;
    }

    public void OnAttackButton()
    {
        if (movingCharacter == null) return;
        actionCommandUi?.Show(false);

        // 自分の射程を表示
        highlighter.ShowAttackRange(movingCharacter.position, movingCharacter.attackRange);
        phase = Phase.PlayerCharacterTargetSelection;
    }

    public void OnWaitButton()
    {
        if (movingCharacter == null) return;

        // ★階段の上なら次階層へ
        if (mapData != null && movingCharacter.position == mapData.StairsPos)
        {
            StartCoroutine(GoNextFloorRoutine());
            return;
        }

        FinishAction();
    }

    IEnumerator GoNextFloorRoutine()
    {
        if (isAiProcessing) yield break;
        isAiProcessing = true;

        actionCommandUi?.Show(false);
        highlighter.ClearRange();
        currentMovableRange.Clear();

        // 次階層生成
        DungeonManager.Instance.currentFloor += 1;
        mapData.GenerateDungeon();

        isAiProcessing = false;
    }

    public void ResetPhaseForNextFloor()
    {
        phase = Phase.PlayerCharacterSelection;
        isAiProcessing = false;

        selectedCharacter = null;
        movingCharacter = null;

        actionCommandUi?.Show(false);
        highlighter.ClearRange();

        StartCoroutine(phasePanelUi.PanelAnim("PLAYER TURN"));
    }

    // ★新規メソッド：敵の上にマウスがあるときだけ範囲を表示
    void HandleEnemyHover()
    {
        // キャラを選択中の時は、自分の移動・攻撃範囲の表示を優先するため処理しない
        if (phase != Phase.PlayerCharacterSelection) return;

        Vector2Int gridPos = GetMouseGridPos();
        Character c = CM.GetCharacter(gridPos);

        // 敵ホバー時の表示を固有射程に対応
        if (c != null && c.isEnemy && !c.IsDead)
        {
            highlighter.ShowRange(c.position, c.moveRange);
            // 1固定だったのを c.attackRange に変更
            highlighter.ShowAttackRange(c.position, c.attackRange);
        }
        else
        {
            // 敵からマウスが外れたら表示をクリア
            highlighter.ClearRange();
        }
    }
}