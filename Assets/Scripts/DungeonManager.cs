using DG.Tweening;
using System.Collections.Generic;
using UnityEngine;

public class DungeonManager : MonoBehaviour
{
    public static DungeonManager Instance;

    public int currentFloor = 1;

    [Header("Optional (auto-find if null)")]
    [SerializeField] private Mapcreate mapCreator;

    [Header("Audio")]
    [SerializeField] private AudioSource bgmSource;
    [SerializeField] private List<AudioClip> normalBgmList = new List<AudioClip>();
    [SerializeField] private AudioClip bossBgm;
    [SerializeField] private float fadeDuration = 1.0f; // フェードにかける時間

    [Range(0f, 1f)]
    [SerializeField] private float targetVolume = 0.4f;
    // BGMを切り替えるメソッド
    public void UpdateBgm(AudioClip targetClip)
    {
        if (bgmSource == null || targetClip == null) return;
        if (bgmSource.clip == targetClip) return;

        Sequence seq = DOTween.Sequence();
        seq.Append(bgmSource.DOFade(0, fadeDuration))
           .AppendCallback(() => {
               bgmSource.Stop();
               bgmSource.clip = targetClip;
               bgmSource.Play();
           })
           .Append(bgmSource.DOFade(targetVolume, fadeDuration));
    }

    // ★追加：通常曲リストからランダムに1曲選ぶメソッド
    public AudioClip GetRandomNormalBgm()
    {
        if (normalBgmList.Count == 0) return null;
        return normalBgmList[Random.Range(0, normalBgmList.Count)];
    }
    // ボス戦用クリップのゲッター（Mapcreateで使用）
    public AudioClip BossBgmClip => bossBgm;

    // ★ボス撃破時に呼ぶ停止メソッド
    public void StopBgmWithFade()
    {
        if (bgmSource != null)
        {
            bgmSource.DOFade(0, fadeDuration).OnComplete(() => bgmSource.Stop());
        }
    }



    private void Awake()
    {
        

        if (Instance != null && Instance != this)
        {
            Debug.Log($"[CM Awake] DUPLICATE destroy this={GetInstanceID()} keep={Instance.GetInstanceID()}");
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }


    private void Start()
    {
        if (mapCreator == null)
            mapCreator = Object.FindFirstObjectByType<Mapcreate>();
    }

    public void NextFloor()
    {
        currentFloor++;
        Debug.Log($"<color=yellow>{currentFloor}階に到達！</color>");

        if (mapCreator == null)
            mapCreator = Object.FindFirstObjectByType<Mapcreate>();

        if (mapCreator == null)
        {
            Debug.LogError("[DungeonManager] Mapcreate が見つかりません。");
            return;
        }

        mapCreator.GenerateDungeon();
    }

    public void SetMapCreator(Mapcreate creator)
    {
        mapCreator = creator;
    }
}
