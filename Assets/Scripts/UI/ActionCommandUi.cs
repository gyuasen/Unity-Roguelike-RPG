using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ActionCommandUi : MonoBehaviour
{
    // ActionCommandのUIを管理する
    [SerializeField] GameObject attackButton;
    [SerializeField] GameObject waitButton;

    //効果音
    [SerializeField] private AudioClip clickSe;
    [SerializeField] private AudioClip clickSe2;
    public void Show(bool isActive)
    {
        attackButton.SetActive(isActive);
        waitButton.SetActive(isActive);
    }

    //ボタンから呼び出すメソッド
    public void PlayClickSound()
    {
        PlaySe(clickSe);
    }

    //2つ目の音を鳴らす
    public void PlayClickSound2()
    {
        PlaySe(clickSe2);
    }

    // 音量や位置を共通化
    private void PlaySe(AudioClip clip)
    {
        if (clip != null)
        {
            //音が小さくならないように、カメラで鳴らす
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
