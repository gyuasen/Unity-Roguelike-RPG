using System.Collections;
using TMPro;
using UnityEngine;

public class DropMessageUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI text;
    [SerializeField] private float displayTime = 2f;

    private Coroutine routine;
    private bool subscribed;

    private IEnumerator Start()
    {
        if (text == null) text = GetComponent<TextMeshProUGUI>();

        // ★Textは非表示にするが、GameObjectは消さない
        if (text != null) text.enabled = false;

        // ★DropManager.Instance が生成されるまで待つ（順番事故対策）
        while (DropManager.Instance == null)
            yield return null;

        DropManager.Instance.OnDropMessage += Show;
        subscribed = true;

        // Debug.Log("[DropUI] subscribed");
    }

    private void OnDisable()
    {
        if (subscribed && DropManager.Instance != null)
        {
            DropManager.Instance.OnDropMessage -= Show;
            subscribed = false;
        }
    }

    public void Show(string message)
    {
        // Debug.Log("[DropUI] Show called: " + message);

        if (text == null) return;

        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(ShowRoutine(message));
    }

    private IEnumerator ShowRoutine(string message)
    {
        text.text = message;
        text.enabled = true;

        yield return new WaitForSeconds(displayTime);

        text.enabled = false;
        routine = null;
    }
}
