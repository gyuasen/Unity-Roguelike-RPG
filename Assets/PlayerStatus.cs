using System;
using System.Collections;
using UnityEngine;

public class PlayerStatus : MonoBehaviour
{
    public event Action OnStatusChanged;
    public event Action OnDied;

    [Header("Reference")]
    [SerializeField] private PlayerEquipment equipment;
    [SerializeField] private EquipmentDataSO equipmentDataSO;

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
    [SerializeField] private float baseEvasion = 0.03f;

    [SerializeField, HideInInspector] private int currentHP;
    [SerializeField, HideInInspector] private int currentMP;

    [SerializeField] private int attackBuff;
    private Coroutine attackBuffCoroutine;

    public int Level => level;
    public int CurrentExp => currentExp;
    public int ExpToNextLevel => expToNextLevel;

    public int MaxHP => baseHP + EquipHP;
    public int MaxMP => baseMP + EquipMP;

    public int Attack => baseAttack + EquipAttack + attackBuff;
    public int Defense => baseDefense + EquipDefense;

    public float CriticalRate => baseCritical + EquipCritical;
    public float EvasionRate => baseEvasion + EquipEvasion;

    public int CurrentHP => currentHP;
    public int CurrentMP => currentMP;

    public bool IsDead => currentHP <= 0;

    public int EquipHP => SumInt(e => e.TotalHP(equipmentDataSO));
    public int EquipMP => SumInt(e => e.TotalMP(equipmentDataSO));
    public int EquipAttack => SumInt(e => e.TotalAttack(equipmentDataSO));
    public int EquipDefense => SumInt(e => e.TotalDefense(equipmentDataSO));
    public float EquipCritical => SumFloat(e => e.TotalCritical(equipmentDataSO));
    public float EquipEvasion => SumFloat(e => e.TotalEvasion(equipmentDataSO));

    public float EquipCriticalDamage => SumFloat(e => e.TotalCriticalDamage(equipmentDataSO));
    public float CriticalDamage => EquipCriticalDamage; // baseが欲しければ baseCriticalDamage を追加して足す



    private void Awake()
    {
        InitIfNeeded();
    }

    private void Start()
    {
        // 既にAwakeで初期化済みなら安全だが、保険で呼んでもOK
        InitIfNeeded();
        OnStatusChanged?.Invoke();
    }
    public void AddExp(int amount)
    {
        if (amount <= 0) return;

        currentExp += amount;

        // レベルアップ判定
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

        // 次の必要EXP（お好みで調整）
        expToNextLevel = Mathf.RoundToInt(expToNextLevel * 1.2f);

        // ついでに成長（必要なら）
        baseHP += 5;
        baseAttack += 1;
        baseDefense += 1;

        // レベルアップでHP/MPは「回復させる or させない」選べる
        // 回復させたいなら：
        // currentHP = MaxHP;
        // currentMP = MaxMP;

        Debug.Log($"[LEVEL UP] Lv{level}  NextEXP={expToNextLevel}");
    }


    private void InitIfNeeded()
    {
        // すでに正のHPなら触らない（ロード・継続にも対応しやすい）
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
        // 装備変更でMaxが変わるので「回復」ではなく「はみ出しだけ調整」
        currentHP = Mathf.Min(currentHP, MaxHP);
        currentMP = Mathf.Min(currentMP, MaxMP);

        OnStatusChanged?.Invoke();
    }
    public int CalculateDamageTaken(int rawAttack, float attackerCritRate, float attackerCritDamage, out bool isCrit)
    {
        int def = Defense;
        int reduced = Mathf.Max(1, rawAttack - def);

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

        if (currentHP <= 0)
        {
            OnDied?.Invoke();
        }
    }

    public void AddAttackBuff(int amount, float duration)
    {
        if (amount <= 0 || duration <= 0f) return;

        if (attackBuffCoroutine != null)
            StopCoroutine(attackBuffCoroutine);

        attackBuffCoroutine = StartCoroutine(AttackBuffRoutine(amount, duration));
    }

    private IEnumerator AttackBuffRoutine(int amount, float duration)
    {
        attackBuff += amount;
        OnStatusChanged?.Invoke();

        yield return new WaitForSeconds(duration);

        attackBuff -= amount;
        attackBuff = Mathf.Max(0, attackBuff);
        OnStatusChanged?.Invoke();

        attackBuffCoroutine = null;
    }
}
