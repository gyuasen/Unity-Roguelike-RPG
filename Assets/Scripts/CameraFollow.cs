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
        // ★最重要：生成・座標確定が終わるのを1フレーム待つ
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

        // まだ準備できてない間は追従しない（寄ってくるのを防ぐ）
        if (!ready)
        {
            transform.position = target.position + offset; // 念のため常に同期
            return;
        }

        Vector3 targetPos = target.position + offset;
        transform.position = Vector3.Lerp(transform.position, targetPos, smoothSpeed * Time.deltaTime);
    }

    // ターゲットを後からセットする用（Spawnerから呼ぶ）
    public void SetTarget(Transform newTarget, bool snapNow = true)
    {
        target = newTarget;

        if (snapNow && target != null)
        {
            // その瞬間にSnapして「寄ってくる」を潰す
            transform.position = target.position + offset;
            ready = true;
        }
        else
        {
            ready = false;
        }
    }
}
