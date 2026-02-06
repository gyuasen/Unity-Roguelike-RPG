using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;
using UnityEngine.Events;
using UnityEngine.UI;

public class PhasePanelUi : MonoBehaviour
{
    [SerializeField] Text text;
    private void Start()
    {
        //rotationを90にする
        transform.rotation = Quaternion.Euler(90, 0, 0);
    }

    //OnEndAnimは渡された関数をアニメーション終了時に実行
    public IEnumerator PanelAnim(string messge ,UnityAction OnEndAnim = null)//何も渡されなかったらnull
    {
        text.text = messge;
        //1フレーム待機
        yield return new WaitForSeconds(0.5f);
        //0(0,0,0)に近づける(DOTween) WaitForCompletion:アニメーション終了まで待ってくれる　0.7f
        yield return transform.DORotate(new Vector3(0,0,0),0.7f).WaitForCompletion();
        yield return new WaitForSeconds(1f);
        //90に戻す(DOTween)
        transform.DORotate(new Vector3(90, 0, 0), 0.7f);

        OnEndAnim?.Invoke();

    }
    private void OnDisable()
    {
        transform.DOKill();
    }

}
