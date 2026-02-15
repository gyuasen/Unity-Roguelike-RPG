using UnityEngine;

public class CameraAdjuster : MonoBehaviour
{
    public void FitToMap(int width, int height)
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        // 自動計算をせず、常に5に設定する
        cam.orthographicSize = 6f;

        // もし将来的に調整したくなった時のために、
        // インスペクターからこの数値をいじれるように変数にしてもOKです
    }
}
