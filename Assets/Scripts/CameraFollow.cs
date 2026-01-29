using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target; // 追従対象
    public float smoothSpeed = 5.0f; // 追従の滑らかさ
    public Vector3 offset = new Vector3(0, 0, -10); // カメラのオフセット

    void LateUpdate()
    {
        if (target == null) return;

        // クローンの位置にオフセットを加えた目標地点
        Vector3 targetPosition = target.position + offset;

        // 滑らかに移動（2026年標準のLerp補完）
        transform.position = Vector3.Lerp(transform.position, targetPosition, smoothSpeed * Time.deltaTime);
    }
    // スポーン時に瞬時にカメラを合わせるためのメソッド
    public void SnapToTarget()
    {
        if (target == null) return;
        transform.position = target.position + offset;
    }
}
