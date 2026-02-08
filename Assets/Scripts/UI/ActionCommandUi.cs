using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ActionCommandUi : MonoBehaviour
{
    // ActionCommandのUIを管理する
    [SerializeField] GameObject attackButton;
    [SerializeField] GameObject waitButton;

    // ★追加：鳴らしたい効果音（インスペクターでセット）
    [SerializeField] private AudioClip clickSe;
    [SerializeField] private AudioClip clickSe2;
    public void Show(bool isActive)
    {
        attackButton.SetActive(isActive);
        waitButton.SetActive(isActive);
    }

    // ★追加：ボタンから呼び出すためのメソッド
    public void PlayClickSound()
    {
        PlaySe(clickSe);
    }

    // ★追加：2つ目の音を鳴らす関数
    public void PlayClickSound2()
    {
        PlaySe(clickSe2);
    }

    // 音量や位置を共通化するための内部メソッド
    private void PlaySe(AudioClip clip)
    {
        if (clip != null)
        {
            // 音が小さくならないよう、カメラの位置で鳴らす
            AudioSource.PlayClipAtPoint(clip, Camera.main.transform.position, 1.0f);
        }
    }
    public void ShowAttackButton(bool isActive)
    {
        attackButton.SetActive(isActive);
    }

    public void ShowWaitButton(bool isActive)
    {
        waitButton.SetActive(isActive);
    }
}
