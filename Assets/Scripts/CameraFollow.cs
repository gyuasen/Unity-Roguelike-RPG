using System.Collections;
using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public float smoothSpeed = 5f;
    public Vector3 offset = new Vector3(0, 0, -10);

    private bool ready = false;

    private IEnumerator Start()
    {
        //生成・座標確定が終わるのを1フレーム待つ
        yield return null;

        if (target != null)
        {
            transform.position = target.position + offset; // 初期Snap
            ready = true;
        }
    }

    void LateUpdate()
    {
        if (target == null) return;

        // まだ準備できてない間は寄ってくるのを防ぐ
        if (!ready)
        {
            transform.position = target.position + offset;//同期
            return;
        }

        Vector3 targetPos = target.position + offset;
        transform.position = Vector3.Lerp(transform.position, targetPos, smoothSpeed * Time.deltaTime);
    }

    // ターゲットを後からセット,Spawnerから呼ぶ
    public void SetTarget(Transform newTarget, bool snapNow = true)
    {
        target = newTarget;

        if (snapNow && target != null)
        {
            transform.position = target.position + offset;
            ready = true;
        }
        else
        {
            ready = false;
        }
    }
}
