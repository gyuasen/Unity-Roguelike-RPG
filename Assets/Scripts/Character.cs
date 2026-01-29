using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;
public class Character : MonoBehaviour
{
    [SerializeField] int hp;
    [SerializeField] int at;

    [SerializeField] Vector2Int positionInt;
    public int moveRange = 3; // キャラごとの移動力（インスペクターで設定）
    public bool isEnemy; // インスペクターで敵プレハブはこれをONにする

    public Vector2Int position { get => positionInt; }
    // 外部から座標を更新する
    // ★従来の SetPosition (引数が Vector2Int 1つのもの)
    public void SetPosition(Vector2Int newPos)
    {
        positionInt = newPos;
        // ★ transform.positionを直接変えず、DOMoveで滑らかに移動させる（0.3秒）
        transform.DOMove(new Vector3(newPos.x + 0.5f, newPos.y + 0.5f, 0), 0.3f).SetEase(Ease.OutQuad);
    }

    // 選択された時の見た目（簡易版）
    public void SetSelected(bool isSelected)
    {
        GetComponent<SpriteRenderer>().color = isSelected ? Color.yellow : Color.white;
    }

    public int AttackPower { get => at; } // 攻撃力取得用
    public bool IsDead { get => hp <= 0; } // 死亡判定
    public void Damage(int value)
    {
        hp -= value;
        Debug.Log($"{gameObject.name} は {value} のダメージを受けた！ 残りHP: {hp}");
        if (hp <= 0)
        {
            hp = 0;
            // 死亡時の処理（とりあえず消す例）
            gameObject.SetActive(false);
        }
    }
}
//選択タイルの取得
//キャラの選択
//選択タイルの座標とキャラの座標を比較する
//全てのキャラを管理するクラスを作る
//キャラの移動