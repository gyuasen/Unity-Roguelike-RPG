using System;
using System.Collections;
using UnityEngine;

public class PlayerStatus : MonoBehaviour
{
    public event Action OnStatusChanged;
    public event Action OnDied;
    public event Action<int> OnDamaged;

    [Header("Reference")]
    [SerializeField] private PlayerEquipment equipment;          // 敵はnullでもOK
    [SerializeField] private EquipmentDataSO equipmentDataSO;    // 敵はnullでもOK

    [Header("Level / EXP")]
    [SerializeField] private int level = 1;
    [SerializeField] private int currentExp = 0;
    [SerializeField] private int expToNextLevel = 100;

    [Header("Base Status")]
    [SerializeField] private int baseHP = 100;
    [SerializeField] private int baseMP = 30;
    [SerializeField] private int baseAttack = 10;
    [SerializeField] private int baseDefense = 5;

    [SerializeField] private float baseCritical = 0.05f;
    [SerializeField] private float baseCriticalDamage = 0.50f; // ★追加：クリダメ(例: 0.5 = +50%)

    [SerializeField] private float baseEvasion = 0.03f;

    [SerializeField, HideInInspector] private int currentHP;
    [SerializeField, HideInInspector] private int currentMP;

    [Header("Turn Buffs")]
    [SerializeField] private int attackBuff;
    [SerializeField] private int defenseBuff;
    private Coroutine attackBuffCoroutine;
    private Coroutine defenseBuffCoroutine;

    public int Level => level;
    public int CurrentExp => currentExp;
    public int ExpToNextLevel => expToNextLevel;

    public int MaxHP => baseHP + EquipHP;
    public int MaxMP => baseMP + EquipMP;

    private int attackBuffTurnsLeft;
    private int defenseBuffTurnsLeft;

    public int Attack => baseAttack + EquipAttack + attackBuff;
    public int Defense => baseDefense + EquipDefense + defenseBuff;

    public float CriticalRate => baseCritical + EquipCritical;
    public float CriticalDamage => baseCriticalDamage + EquipCriticalDamage; // ★base+equip
    public float EvasionRate => baseEvasion + EquipEvasion;

    public int CurrentHP => currentHP;
    public int CurrentMP => currentMP;

    public bool IsDead => currentHP <= 0;

    // 装備が無い(敵など)場合は0
    public int EquipHP => SumInt(e => e.TotalHP(equipmentDataSO));
    public int EquipMP => SumInt(e => e.TotalMP(equipmentDataSO));
    public int EquipAttack => SumInt(e => e.TotalAttack(equipmentDataSO));
    public int EquipDefense => SumInt(e => e.TotalDefense(equipmentDataSO));
    public float EquipCritical => SumFloat(e => e.TotalCritical(equipmentDataSO));
    public float EquipEvasion => SumFloat(e => e.TotalEvasion(equipmentDataSO));
    public float EquipCriticalDamage => SumFloat(e => e.TotalCriticalDamage(equipmentDataSO));

    private void Awake()
    {
        InitIfNeeded();
    }

    private void Start()
    {
        InitIfNeeded();
        OnStatusChanged?.Invoke();
    }

    private void InitIfNeeded()
    {
        if (currentHP > 0) return;

        int hpInit = MaxHP;
        if (hpInit <= 0) hpInit = Mathf.Max(1, baseHP);
        currentHP = hpInit;

        int mpInit = MaxMP;
        if (mpInit < 0) mpInit = 0;
        currentMP = mpInit;
    }

    public void ResetToMax()
    {
        currentHP = MaxHP;
        currentMP = MaxMP;
        OnStatusChanged?.Invoke();
    }

    private void OnEnable()
    {
        if (equipment != null)
            equipment.OnEquipmentChanged += OnEquipmentChanged;
    }

    private void OnDisable()
    {
        if (equipment != null)
            equipment.OnEquipmentChanged -= OnEquipmentChanged;
    }

    private void OnEquipmentChanged()
    {
        // ★回復しない：はみ出しだけ調整
        currentHP = Mathf.Min(currentHP, MaxHP);
        currentMP = Mathf.Min(currentMP, MaxMP);
        OnStatusChanged?.Invoke();
    }

    public void AddExp(int amount)
    {
        if (amount <= 0) return;

        currentExp += amount;

        while (currentExp >= expToNextLevel)
        {
            currentExp -= expToNextLevel;
            LevelUp();
        }

        OnStatusChanged?.Invoke();
    }

    private void LevelUp()
    {
        level++;
        expToNextLevel = Mathf.RoundToInt(expToNextLevel * 1.2f);

        int hpUp = UnityEngine.Random.Range(3, 8);
        int atkUp = UnityEngine.Random.Range(1, 4);
        int defUp = UnityEngine.Random.Range(0, 3);
        float critUP = UnityEngine.Random.Range(0f, 1f);

        baseHP += hpUp;
        baseAttack += atkUp;
        baseDefense += defUp;
        baseCritical += critUP * 0.01f; // ★クリティカル率を%で加算

        Debug.Log($"[LEVEL UP] Lv{level}  HP+{hpUp} ATK+{atkUp} DEF+{defUp}  NextEXP={expToNextLevel}");
    }

    /// <summary>
    /// ★防御＋クリティカル込みで「最終被ダメ」を返す
    /// attackerCritDamage は「+何%か」（例: 0.5 = +50%）
    /// </summary>
    public int CalculateDamageTaken(int rawAttack, float attackerCritRate, float attackerCritDamage, out bool isCrit)
    {
        int def = Defense;

        // 防御軽減（最低1ダメ）
        int reduced = Mathf.Max(1, rawAttack - def);

        // クリ判定
        float roll = UnityEngine.Random.value;
        isCrit = roll < attackerCritRate;

        int beforeCrit = reduced;

        if (isCrit)
        {
            float mul = 1f + Mathf.Max(0f, attackerCritDamage);
            reduced = Mathf.Max(1, Mathf.RoundToInt(reduced * mul));
        }

        Debug.Log(
            $"[DMG] rawATK={rawAttack} DEF={def} base={beforeCrit} " +
            $"critRoll={roll:F3} critRate={attackerCritRate:F3} crit={isCrit} " +
            $"critDmg={attackerCritDamage:F3} final={reduced}"
        );

        return reduced;
    }

    private int SumInt(Func<EquipmentInstance, int> selector)
    {
        if (equipment == null || equipmentDataSO == null) return 0;

        int total = 0;
        foreach (var e in equipment.GetAll())
        {
            if (e == null) continue;
            total += selector(e);
        }
        return total;
    }

    private float SumFloat(Func<EquipmentInstance, float> selector)
    {
        if (equipment == null || equipmentDataSO == null) return 0f;

        float total = 0f;
        foreach (var e in equipment.GetAll())
        {
            if (e == null) continue;
            total += selector(e);
        }
        return total;
    }

    public void HealHP(int amount)
    {
        if (amount <= 0) return;
        currentHP = Mathf.Min(currentHP + amount, MaxHP);
        OnStatusChanged?.Invoke();
    }

    public void HealMP(int amount)
    {
        if (amount <= 0) return;
        currentMP = Mathf.Min(currentMP + amount, MaxMP);
        OnStatusChanged?.Invoke();
    }

    public void TakeDamage(int amount)
    {
        if (amount <= 0) return;

        currentHP = Mathf.Max(0, currentHP - amount);
        OnStatusChanged?.Invoke();

        OnDamaged?.Invoke(amount);

        if (currentHP <= 0)
            OnDied?.Invoke();
    }

    public void AddDefenseBuffTurns(int amount, int turns)
    {
        if (amount <= 0 || turns <= 0) return;

        defenseBuff = Mathf.Max(defenseBuff, amount);
        defenseBuffTurnsLeft = Mathf.Max(defenseBuffTurnsLeft, turns);
        OnStatusChanged?.Invoke();
    }
    public void AddAttackBuffTurns(int amount, int turns)
    {
        if (amount <= 0 || turns <= 0) return;

        attackBuff = Mathf.Max(attackBuff, amount);      // 上書き方式（強い方優先）
        attackBuffTurnsLeft = Mathf.Max(attackBuffTurnsLeft, turns);
        OnStatusChanged?.Invoke();
    }

    public void TickTurnBuffs()
    {
        bool changed = false;

        if (attackBuffTurnsLeft > 0)
        {
            attackBuffTurnsLeft--;
            if (attackBuffTurnsLeft <= 0)
            {
                attackBuff = 0;
                changed = true;
            }
        }

        if (defenseBuffTurnsLeft > 0)
        {
            defenseBuffTurnsLeft--;
            if (defenseBuffTurnsLeft <= 0)
            {
                defenseBuff = 0;
                changed = true;
            }
        }

        if (changed) OnStatusChanged?.Invoke();
    }
}
