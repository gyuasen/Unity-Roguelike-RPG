using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using System.Collections;
public class PlayerStatusUi : MonoBehaviour
{
    [SerializeField] private Slider hpSlider;
    [SerializeField] private TextMeshProUGUI hpText;
    [SerializeField] private TextMeshProUGUI nameText; //表示したいキャラ指定
    [SerializeField] private TextMeshProUGUI damageText;
    [SerializeField] private CanvasGroup canvasGroup;
    private PlayerStatus targetStatus;
    private Coroutine hideCoroutine;

    private void Awake()
    {
        // 初期状態は隠しておく
        if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup != null) canvasGroup.alpha = 0f;
    }

    public void SetTarget(PlayerStatus newStatus, string name)
    {
        if (targetStatus != null)
        {
            targetStatus.OnStatusChanged -= HandleStatusChanged;
            targetStatus.OnDamaged -= SetDamageValue; 
        }

        targetStatus = newStatus;
        nameText.text = name;

        if (targetStatus != null)
        {
            targetStatus.OnStatusChanged += HandleStatusChanged;
            targetStatus.OnDamaged += SetDamageValue;
            UpdateUi(); // 数値を最新にする

            if (canvasGroup != null)
            {
                canvasGroup.DOKill();
                canvasGroup.alpha = 0f; // セットされた瞬間に見えるようにする
            }
            if (damageText != null) damageText.text = "";
        }
    }

    // ステータスが変わった（ダメージを受けた等）時に呼ばれる
    private void HandleStatusChanged()
    {
        UpdateUi();
        ShowTemporarily(); // 表示する
    }

    private void ShowTemporarily()
    {
        if (canvasGroup == null) return;

        // すでに隠す予約があればキャンセル
        if (hideCoroutine != null) StopCoroutine(hideCoroutine);

        // UIを表示（ふわっと出す）
        canvasGroup.DOKill();
        canvasGroup.DOFade(1f, 0.2f);

        // 2秒後に隠すコルーチンを開始
        hideCoroutine = StartCoroutine(HideAfterDelay(2.0f));
    }

    private IEnumerator HideAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        canvasGroup.DOFade(0f, 0.5f); //ふわっと消す
    }

    public void UpdateUi()
    {
        if (targetStatus == null) return;

        hpSlider.maxValue = targetStatus.MaxHP;

        // 現在のHPを取得
        int currentHp = targetStatus.CurrentHP;

        // 前のアニメーションを止める
        hpSlider.DOKill();

        if (currentHp <= 0)
        {
            // HPが0ならアニメーションさせず即座に0にする（残って見えるのを防ぐ）
            hpSlider.value = 0;
        }
        else
        {
            // 0より大きいなら滑らかに減らす
            hpSlider.DOValue(currentHp, 0.25f).SetEase(Ease.OutQuad);
        }

        hpText.text = $"{Mathf.Max(0, currentHp)} / {targetStatus.MaxHP}";
    }
    // ダメージ数値をセットして表示するメソッド
    public void SetDamageValue(int damage)
    {

        if (damageText != null)
        {
            damageText.text = $"{damage}ダメージ";
            // 演出：少し強調して表示
            damageText.transform.DOKill();
            damageText.transform.localScale = Vector3.one * 0.8f;
            damageText.transform.DOScale(1.0f, 0.2f);
        }
        // ダメージ反映直後にUIを強制更新して、スライダーの残りを防ぐ
    UpdateUi(); 
    }
    private void OnDestroy()
    {
        if (targetStatus != null)
        {
            targetStatus.OnStatusChanged -= HandleStatusChanged;
            targetStatus.OnDamaged -= SetDamageValue; // ★追加
        }
    }
}