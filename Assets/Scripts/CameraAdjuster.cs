using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CameraAdjuster : MonoBehaviour
{
    public void FitToMap(int width, int height)
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        // 1. カメラをマップの中央に配置 (Z軸は-10など手前に置く)
        float centerX = width / 2f;
        float centerY = height / 2f;
        cam.transform.position = new Vector3(centerX, centerY, -10f);

        // 2. カメラのサイズ(Orthographic Size)を調整
        // 画面の縦横比を考慮して、マップ全体が収まるように計算
        float screenRatio = (float)Screen.width / Screen.height;
        float targetRatio = (float)width / height;

        if (screenRatio >= targetRatio)
        {
            // 画面が横に長い場合：高さ基準でサイズを決める
            cam.orthographicSize = height / 2f + 1f; // +1は余白
        }
        else
        {
            // 画面が縦に長い場合：幅を基準にサイズを計算する
            cam.orthographicSize = (width / 2f + 1f) / screenRatio;
        }
    }
}
