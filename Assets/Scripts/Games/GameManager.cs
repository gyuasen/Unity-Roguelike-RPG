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
        EnemyTurn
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
        Debug.Log($"[GM] CM.Instance id = {CharactersManager.Instance.GetInstanceID()}");

        Vector2Int pos = GetMouseGridPos();
        Character c = CM.GetCharacter(pos);
        Debug.Log($"clicked={c?.name} enemy={c?.isEnemy} dead={c?.IsDead} status={(c != null ? c.GetComponent<PlayerStatus>() : null)}");
        if (c != null)
        {
            var ps = c.GetComponent<PlayerStatus>();
            if (ps != null) Debug.Log($"PlayerStatus HP={ps.CurrentHP}/{ps.MaxHP} baseHP? (inspector)");
        }



        if (c != null && !c.isEnemy)
        {
            selectedCharacter = c;
            selectedCharacter.SetSelected(true);

            currentMovableRange = highlighter.ShowRange(c.position, c.moveRange);

            phase = Phase.PlayerCharacterMoveSelection;
            actionCommandUi?.Show(true);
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
        Character occupant = CM.GetCharacter(pos);

        // 床判定
        if (mapData.GetTileAt(new Vector3Int(pos.x, pos.y, 0)) != 1)
        {
            CancelSelection();
            return;
        }

        // 範囲判定
        if (!currentMovableRange.Contains(pos))
        {
            CancelSelection();
            return;
        }

        // 他キャラがいたら不可
        if (occupant != null && occupant != selectedCharacter)
        {
            Debug.Log("そのマスには他のキャラがいます");
            return;
        }

        movingCharacter = selectedCharacter;
        movingCharacter.SetPosition(pos);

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
        if (movingCharacter == null)
        {
            CancelSelection();
            return;
        }

        Vector2Int pos = GetMouseGridPos();
        Character target = CM.GetCharacter(pos);

        if (target != null && target.isEnemy)
        {
            target.Damage(movingCharacter.AttackPower);
            CM.RemoveDead();
            FinishAction();
        }
        else
        {
            // ★攻撃キャンセル → コマンド選択に戻す（移動には戻さない）
            highlighter.ClearRange();
            phase = Phase.PlayerCharacterCommandSelection;
            actionCommandUi?.Show(true);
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

            // ★最善：隣接してたら移動せず先に殴る（斜めも含む）
            if (IsAdjacent(e.position, target.position))
            {
                target.Damage(e.AttackPower);
                CM.RemoveDead();
                yield return new WaitForSeconds(0.2f);
                continue;
            }

            Vector2Int next = CalculateBestMovePos(e, target.position);
            e.SetPosition(next);

            // Tween(0.3s)に合わせて少し待つ（移動が見た目上完了してから判定）
            yield return new WaitForSeconds(0.35f);

            // ★移動後も隣接なら攻撃（斜め含む）
            if (IsAdjacent(e.position, target.position))
            {
                target.Damage(e.AttackPower);
                CM.RemoveDead();
            }

            yield return new WaitForSeconds(0.2f);
        }

        isAiProcessing = false;
        phase = Phase.PlayerCharacterSelection;
        yield return StartCoroutine(phasePanelUi.PanelAnim("PLAYER TURN"));
    }

    // ★追加：斜め隣接も「射程1」として扱う（ローグライク向け）
    bool IsAdjacent(Vector2Int a, Vector2Int b)
    {
        int dx = Mathf.Abs(a.x - b.x);
        int dy = Mathf.Abs(a.y - b.y);
        return dx <= 1 && dy <= 1 && (dx + dy) != 0;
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
        float min = float.MaxValue;

        foreach (var p in range)
        {
            // 目的地に他キャラがいたら除外（自分の現在地はOK）
            if (CM.GetCharacter(p) != null && p != enemy.position) continue;

            float d = Vector2Int.Distance(p, target);
            if (d < min)
            {
                min = d;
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
        highlighter.ShowAttackRange(movingCharacter.position, 1);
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

        // 次階層生成（あなたのDungeonManager実装に合わせる）
        DungeonManager.Instance.currentFloor += 1;
        mapData.GenerateDungeon(); // ←既に中でSpawn & ResetPhaseForNextFloorしてるのでOK

        // mapData.GenerateDungeon() の最後で gm.ResetPhaseForNextFloor() を呼んでるので、
        // ここではisAiProcessingだけ戻す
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

}
