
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

    [Header("UI References")]
    [SerializeField] private PlayerStatusUi playerstatus;
    [SerializeField] private PlayerStatusUi enemystatus;


    [SerializeField] private GameObject acidPrefab;
    public Mapcreate mapData;
    public RangeHighlighter highlighter;
    public Grid grid;
    public Transform cursorVisual;

    public static GameManager Instance { get; private set; }

    Character selectedCharacter;
    Character movingCharacter;
    HashSet<Vector2Int> currentMovableRange = new();
    bool hasMoved = false;
    bool isAiProcessing = false;

    void Start()
    {
        phase = Phase.PlayerCharacterSelection;
        StartCoroutine(InitialTurnStart());
    }

    IEnumerator InitialTurnStart()
    {
        isAiProcessing = true;
        SetupPlayerUi();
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

    int GetDistance(Vector2Int a, Vector2Int b)
    {
        return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
    }

    void HandleEnemyHover()
    {
        // 敵情報の表示フェーズ以外（自ターン選択中など）のみ実行
        if (phase != Phase.PlayerCharacterSelection) return;

        Vector2Int pos = GetMouseGridPos();
        Character c = CM.GetCharacter(pos);

        if (c != null && c.isEnemy && !c.IsDead)
        {
            // 範囲表示のみを行う（UIへの干渉を削除）
            highlighter.ShowRange(c.position, c.moveRange);
            highlighter.ShowCustomAttackRange(c);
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

        var enemies = new List<Character>(CM.characters.FindAll(c => c != null && c.isEnemy && !c.IsDead));

        foreach (var e in enemies)
        {

            if (e == null || e.IsDead) continue;

            // ★追加：シャドウボーンの変身処理
            if (e.isShadowBone)
            {
                int floor = DungeonManager.Instance.currentFloor;
                Character copySource = null;

                if (floor == 1)
                {
                    var others = enemies.FindAll(other => other != e && !other.isShadowBone);
                    if (others.Count > 0) copySource = others[Random.Range(0, others.Count)];
                }
                else
                {
                    // ★ここを修正：Instanceの存在と履歴の中身を二重チェック
                    if (EnemyHistoryManager.Instance != null)
                    {
                        var history = EnemyHistoryManager.Instance.GetHistory();
                        if (history.Count > 0)
                        {
                            // 過去に出会った敵の「名前」をランダムに選ぶ
                            string targetName = history[Random.Range(0, history.Count)];

                            // その名前を持つプレハブや敵を探してコピー
                            // もしキャラに「名前からデータを引く」機能があればそれを使うか、
                            // 既存の敵リストから同じ名前のやつを探す
                            var source = CM.characters.Find(c => c != null && c.name.StartsWith(targetName) && !c.isShadowBone);
                            if (source != null) e.CopyFrom(source);
                        }
                    }
                }

                if (copySource != null) e.CopyFrom(copySource);
            }

            if (e.isSlime)
            {
                e.TryDivide();
                yield return new WaitForSeconds(0.3f); // 演出待ち
            }

            Character target = FindNearestPlayer(e);
            if (target == null) continue;
            if (!e.CanAttack(target.position))
            {
                Vector2Int next = CalculateBestMovePos(e, target.position);
                List<Vector3> path = highlighter.GetPath(e.position, next);
                if (path.Count > 0)
                {
                    e.SetPosition(next);
                    yield return StartCoroutine(e.MoveRoutine(path));

                    // ★修正：アシッドボーンなら「歩いた経路すべて」に毒を置く
                    if (e.name.Contains("アシッド") || e.name.Contains("Acid"))
                    {
                        foreach (Vector3 point in path)
                        {
                            // pathはVector3(中心座標)なので、整数(グリッド)に戻す
                            Vector2Int gridPos = new Vector2Int(Mathf.FloorToInt(point.x), Mathf.FloorToInt(point.y));
                            SpawnAcid(gridPos);
                        }
                    }
                }
            }

            if (e.CanAttack(target.position))
            {
                var attackerStatus = e.GetComponent<PlayerStatus>();
                var targetStatus = target.GetComponent<PlayerStatus>();

                int atk = e.AttackPower;
                float critRate = attackerStatus != null ? attackerStatus.CriticalRate : 0f;
                float critDmg = attackerStatus != null ? attackerStatus.CriticalDamage : 0f;

                bool isCrit;
                int finalDamage = (targetStatus != null)
                    ? targetStatus.CalculateDamageTaken(atk, critRate, critDmg, out isCrit)
                    : atk;

                target.Damage(finalDamage);
                CM.RemoveDead();
            }

            e.RotatePattern();
            yield return new WaitForSeconds(0.2f);
        }

        UpdateAllTraps();

        // 3. プレイヤーのバフ更新（InstanceとStatusの両方を二重チェック）
        if (PlayerRuntime.Instance != null)
        {
            var ps = PlayerRuntime.CurrentStatus;
            if (ps != null)
            {
                ps.TickTurnBuffs();
            }
        }

        // 4. フェーズ移行
        isAiProcessing = false;
        phase = Phase.PlayerCharacterSelection;

        // 5. 演出（ここも念のためnullチェック）
        if (phasePanelUi != null)
        {
            yield return StartCoroutine(phasePanelUi.PanelAnim("PLAYER TURN"));
        }
    }

    Vector2Int CalculateBestMovePos(Character enemy, Vector2Int target)
    {
        // mapData が Null の場合の予備取得
        if (mapData == null) mapData = Object.FindFirstObjectByType<Mapcreate>();

        HashSet<Vector2Int> range = highlighter.ShowRange(enemy.position, enemy.moveRange);
        highlighter.ClearRange();

        Vector2Int best = enemy.position;
        float bestScore = float.MaxValue;

        // 現在の攻撃パターンを取得。Nullならデフォルトのひし形射程として扱う
        var pattern = enemy.CurrentPattern;

        foreach (var p in range)
        {
            // 自分自身以外のキャラクターがいる場所はスキップ
            Character occupant = CM.GetCharacter(p);
            if (occupant != null && occupant != enemy) continue;

            int distToTarget = GetDistance(p, target);
            float score = 0;

            // --- 攻撃可能判定 ---
            bool canHit = false;
            if (pattern != null && mapData != null)
            {
                // パターンがある場合は視線をチェック
                canHit = pattern.HasLineOfSight(p, target, mapData);
            }
            else
            {
                // パターンがない場合は単純な距離（ひし形射程）で判定
                canHit = distToTarget <= enemy.attackRange;
            }

            if (canHit)
            {
                // 【引き撃ち】攻撃が届く中で一番「遠い」場所を優先
                score = 100f - distToTarget;
            }
            else
            {
                // 届かないなら近づく
                score = distToTarget + 500f;
            }

            if (score < bestScore)
            {
                bestScore = score;
                best = p;
            }
        }
        return best;
    }

    public void OnAttackButton()
    {
        if (movingCharacter == null) return;
        actionCommandUi?.Show(false);
        highlighter.ShowCustomAttackRange(movingCharacter);
        phase = Phase.PlayerCharacterTargetSelection;
    }

    public void OnWaitButton()
    {
        if (movingCharacter == null) return;

        if (mapData != null && movingCharacter.position == mapData.StairsPos)
        {
            DungeonManager.Instance.NextFloor();
            return;
        }

        FinishAction();
    }

    void SelectTarget()
    {
        Vector2Int pos = GetMouseGridPos();
        Character target = CM.GetCharacter(pos);

        if (target != null && target.isEnemy && movingCharacter != null && movingCharacter.CanAttack(pos))
        {
            var attackerStatus = movingCharacter.GetComponent<PlayerStatus>();
            var targetStatus = target.GetComponent<PlayerStatus>();

            if (enemystatus != null && targetStatus != null)
            {
                // 1. UIのターゲットを「攻撃した敵」に切り替える
                enemystatus.SetTarget(targetStatus, target.name);
            }

            int atk = movingCharacter.AttackPower;
            float critRate = attackerStatus != null ? attackerStatus.CriticalRate : 0f;
            float critDmg = attackerStatus != null ? attackerStatus.CriticalDamage : 0f;

            bool isCrit;
            int finalDamage = (targetStatus != null)
                ? targetStatus.CalculateDamageTaken(atk, critRate, critDmg, out isCrit)
                : atk;

            if (enemystatus != null) enemystatus.SetDamageValue(finalDamage);

            target.Damage(finalDamage);

            if (RunStats.Instance != null)
                RunStats.Instance.totalDamageDealt += finalDamage;

            //CM.RemoveDead();
            FinishAction();
        }
        else
        {
            CancelSelection();
        }
    }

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
        if (selectedCharacter == null)
        {
            Debug.LogWarning("[移動デバッグ] 選択されているキャラクターがいません。");
            CancelSelection();
            return;
        }

        Vector2Int pos = GetMouseGridPos();

        // 1. 自分と同じ位置をクリックした場合
        if (pos == selectedCharacter.position)
        {
            Debug.Log("[移動デバッグ] 現在位置をクリック：その場で待機します。");
            hasMoved = true;
            highlighter.ClearRange();
            currentMovableRange.Clear();
            StartCoroutine(WaitMove());
            return;
        }

        // 2. 青い範囲(currentMovableRange)に入っているかチェック
        if (!currentMovableRange.Contains(pos))
        {
            Debug.Log($"[移動デバッグ] 判定失敗：クリック位置 {pos} は移動可能範囲外です。");
            CancelSelection();
            return;
        }

        // 3. 地形(床=1)のチェック
        if (mapData.GetTileAt(new Vector3Int(pos.x, pos.y, 0)) != 1)
        {
            Debug.LogWarning($"[移動デバッグ] 判定失敗：タイルデータが床(1)ではありません (データ:{mapData.GetTileAt(new Vector3Int(pos.x, pos.y, 0))})");
            CancelSelection();
            return;
        }

        // 4. 経路計算の実行とログ出力
        List<Vector3> path = highlighter.GetPath(selectedCharacter.position, pos);

        if (path != null && path.Count > 0)
        {
            int moveDist = path.Count;
            int maxDist = selectedCharacter.moveRange;

            Debug.Log($"<color=cyan>[移動デバッグ] 経路成功！ 目的地:{pos} / 必要歩数:{moveDist}歩 / キャラ移動力:{maxDist}</color>");

            if (moveDist <= maxDist)
            {
                movingCharacter.SetPosition(pos);
                hasMoved = true;
                StartCoroutine(MoveVisualRoutine(path));
            }
            else
            {
                Debug.LogError($"<color=red>[移動デバッグ] 矛盾発生！ 青マスなのに歩数が移動力を超えています({moveDist} > {maxDist})。RangeHighlighterのGetPathを修正してください。</color>");
                CancelSelection();
            }
        }
        else
        {
            Debug.LogError($"[移動デバッグ] 経路失敗：目的地 {pos} までの道が見つかりませんでした。途中の道が塞がれている可能性があります。");
            CancelSelection();
        }
    }

    IEnumerator MoveVisualRoutine(List<Vector3> path)
    {
        isAiProcessing = true;
        highlighter.ClearRange();
        currentMovableRange.Clear();
        actionCommandUi?.Show(false);

        yield return StartCoroutine(movingCharacter.MoveRoutine(path));
        isAiProcessing = false;

        if (movingCharacter != null && !movingCharacter.IsDead)
        {
            phase = Phase.PlayerCharacterCommandSelection;
            actionCommandUi?.Show(true);
        }
        else
        {
            FinishAction();
        }

    }

    IEnumerator WaitMove()
    {
        phase = Phase.PlayerCharacterCommandSelection;
        yield return new WaitForSeconds(0.35f);
        actionCommandUi?.Show(true);
    }

    void FinishAction()
    {
        hasMoved = false;
        highlighter.ClearRange();
        selectedCharacter?.SetSelected(false);
        selectedCharacter = null;
        movingCharacter = null;

        actionCommandUi?.Show(false);
        phase = Phase.EnemyTurn;
    }

    void CancelSelection()
    {
        if (hasMoved)
        {
            highlighter.ClearRange();
            phase = Phase.PlayerCharacterCommandSelection;
            actionCommandUi?.Show(true);
            return;
        }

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
        StopAllCoroutines(); // 実行中の敵AIなどを全停止

        isAiProcessing = false; // 「処理中」を解除
        phase = Phase.PlayerCharacterSelection; // 「プレイヤー選択」に強制戻し
        hasMoved = false; // 「移動済み」を解除

        // UIリセット
        actionCommandUi?.Show(false);
        highlighter?.ClearRange();

        if (phasePanelUi != null)
            StartCoroutine(phasePanelUi.PanelAnim("PLAYER TURN"));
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

    void SetupPlayerUi()
    {
        var player = PlayerRuntime.CurrentStatus;
        if (playerstatus != null && player != null)
        {
            playerstatus.SetTarget(player, "勇者");
        }
    }

    // 酸を生成するメソッド
    void SpawnAcid(Vector2Int pos)
    {
        // 1. すでにそこに毒があるかチェック（重複防止）
        if (CharactersManager.Instance.activeTraps.Exists(t => t != null && t.gridPos == pos)) return;

        // 2. プレハブの決定（見失っていたらResourcesから再取得）
        GameObject prefabToSpawn = acidPrefab;

        if (prefabToSpawn == null)
        {
            // Resources/AcidFloor という名前にプレハブを置いている場合
            prefabToSpawn = Resources.Load<GameObject>("AcidFloor");
        }

        if (prefabToSpawn == null)
        {
            Debug.LogError("【致命的】アシッドプレハブがGameManagerにセットされておらず、Resources/AcidFloor も見つかりません！");
            return;
        }

        // 3. 生成
        Vector3 spawnPos = new Vector3(pos.x + 0.5f, pos.y + 0.5f, -0.1f);
        GameObject obj = Instantiate(prefabToSpawn, spawnPos, Quaternion.identity);

        var trap = obj.GetComponent<AcidTrap>();
        if (trap != null)
        {
            trap.gridPos = pos;
            // 寿命などの初期設定があればここで行う
        }
    }


    public void CheckAcidDamage(Character c) // 引数は Character c だけ
    {
        if (c == null || c.IsDead || c.isEnemy) return;

        Vector2Int currentPos = c.position;
        foreach (var t in CharactersManager.Instance.activeTraps)
        {
            if (t != null && t.gridPos == currentPos)
            {
                // silent: true を渡してダメージだけ与える
                c.Damage(t.damage, silent: true);
                break;
            }
        }
    }

    // ターン終了時に酸の寿命を減らすメソッド
    void UpdateAllTraps()
    {
        // 1. Instance自体が存在するかチェック
        if (CharactersManager.Instance == null)
        {
            Debug.LogWarning("CharactersManager.Instance が見つかりません。UpdateAllTrapsをスキップします。");
            return;
        }

        // 2. リストが存在するかチェック
        var trapList = CharactersManager.Instance.activeTraps;
        if (trapList == null) return;

        // 3. 逆順で回して、中身が消えていてもエラーにならないようにする
        for (int i = trapList.Count - 1; i >= 0; i--)
        {
            // 罠が既に破壊されている場合はリストから除去
            if (trapList[i] == null)
            {
                trapList.RemoveAt(i);
                continue;
            }

            trapList[i].Tick();
        }
    }

    private void Awake()
    {
        // シングルトン設定：自分自身を Instance に登録する
        if (Instance == null)
        {
            Instance = this;
            // シーンをまたいでも消したくない場合は以下のコメントを外す
            // DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;// 重複していたら古い方を優先して自分を消す
        }
    }
}