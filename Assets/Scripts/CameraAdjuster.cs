using UnityEngine;

public class CameraAdjuster : MonoBehaviour
{
    public void FitToMap(int width, int height)
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        // šˆÊ’u‚ÍG‚ç‚È‚¢i’Ç]‚Æ‹£‡‚·‚é‚½‚ßj

        float screenRatio = (float)Screen.width / Screen.height;
        float targetRatio = (float)width / height;

        if (screenRatio >= targetRatio)
        {
            cam.orthographicSize = height / 2f + 1f;
        }
        else
        {
            cam.orthographicSize = (width / 2f + 1f) / screenRatio;
        }
    }
}
