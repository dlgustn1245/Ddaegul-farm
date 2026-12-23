using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// 한 장이면 Temp/screen.png. Seconds를 0보다 크게 하면 플레이 모드에서 Temp/rec/000.jpg부터 1초에 12장씩 녹화하고 done.txt를 남긴다.
internal class CommandScript : IRunCommand
{
    const float Seconds = 0f;
    const float DayFrom = 0.2f; // 녹화하는 동안 흐를 시간대 (0.2 낮, 0.5 노을, 0.7 밤)
    const float DayTo = 0.7f;

    // 누를 때(초)와 곳. crop이 0 이상이면 그때 앞에서부터 그 번째 작물의 왼쪽을, -1이면 땅의 point를 누른다.
    static readonly (float second, int crop, Vector3 point)[] Touches =
    {
        (1.0f, 0, Vector3.zero),
        (2.0f, 1, Vector3.zero),
        (3.0f, -1, new Vector3(-1.6f, 0f, -2.2f)),
        (3.5f, -1, new Vector3(2.2f, 0f, -2.1f)),
    };

    public void Execute(ExecutionResult result)
    {
        if (Seconds > 0f)
        {
            System.IO.Directory.CreateDirectory("Temp/rec");
            var server = Object.FindAnyObjectByType<FarmServer>();
            server.StartCoroutine(Record(server));
            result.Log("recording");
            return;
        }
        Shoot("Temp/screen.png", 1920, 1080);
        result.Log("Temp/screen.png saved, scene dirty: {0}", SceneManager.GetActiveScene().isDirty);
    }

    // 한 장에 1/12초씩만 흘려, 찍는 데 오래 걸려도 움직임이 고르다.
    static IEnumerator Record(FarmServer server)
    {
        var input = Object.FindAnyObjectByType<FarmInput>();
        int next = 0;
        Time.captureDeltaTime = 1f / 24f;
        for (int i = 0; i < Seconds * 24f; i++)
        {
            server.dayCycle.time = Mathf.Lerp(DayFrom, DayTo, i / 24f / Seconds);
            while (next < Touches.Length && Touches[next].second <= i / 24f)
            {
                var touch = Touches[next++];
                Vector3 point = touch.point;
                if (touch.crop >= 0)
                {
                    var crops = new List<Crop>(server.Crops);
                    crops.Sort((a, b) => a.transform.position.z.CompareTo(b.transform.position.z));
                    point = crops[touch.crop].transform.position + Vector3.left * 0.15f;
                }
                input.Press(Camera.main.WorldToScreenPoint(point), false);
            }
            yield return null;
            if (i % 2 == 0)
            {
                foreach (var crop in server.Crops)
                {
                    crop.SendMessage("LateUpdate"); // 촬영이 LateUpdate보다 먼저라, 말풍선이 기울지 않게 맞춘다
                }
                Shoot($"Temp/rec/{i / 2:000}.jpg", 960, 540);
            }
        }
        Time.captureDeltaTime = 0f;
        System.IO.File.WriteAllText("Temp/rec/done.txt", "ok");
    }

    static void Shoot(string path, int width, int height)
    {
        // UI는 화면 위에 겹쳐 그려져 후처리를 받지 않으므로, 배경 없이 따로 찍어 합친다
        var canvas = GameObject.Find("UI").GetComponent<Canvas>();
        var layers = new Dictionary<GameObject, int>();
        foreach (var t in canvas.GetComponentsInChildren<Transform>(true))
        {
            layers[t.gameObject] = t.gameObject.layer;
            t.gameObject.layer = 5;
        }
        var ui = new GameObject("CaptureUI", typeof(Camera)).GetComponent<Camera>();
        ui.cullingMask = 1 << 5;
        ui.clearFlags = CameraClearFlags.SolidColor;
        ui.backgroundColor = Color.clear;
        ui.allowHDR = false; // HDR에서는 투명도가 남지 않는다
        float distance = canvas.planeDistance;
        var size = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var shot = new Texture2D(width, height, TextureFormat.RGBA32, false);
        try
        {
            var world = Render(Camera.main, size, shot);
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = ui;
            canvas.planeDistance = 1f;
            ui.targetTexture = size; // 캔버스 크기가 이 텍스처에 맞춰진다
            Canvas.ForceUpdateCanvases();
            var over = Render(ui, size, shot);
            for (int i = 0; i < world.Length; i++)
            {
                float rest = 1f - over[i].a / 255f;
                world[i] = new Color32(Add(over[i].r, world[i].r, rest), Add(over[i].g, world[i].g, rest), Add(over[i].b, world[i].b, rest), 255);
            }
            shot.SetPixels32(world);
            System.IO.File.WriteAllBytes(path, path.EndsWith(".jpg") ? shot.EncodeToJPG(92) : shot.EncodeToPNG());
        }
        finally
        {
            canvas.worldCamera = null;
            canvas.planeDistance = distance;
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            foreach (var pair in layers)
            {
                pair.Key.layer = pair.Value;
            }
            Object.DestroyImmediate(ui.gameObject);
            Object.DestroyImmediate(size);
            Object.DestroyImmediate(shot);
        }
    }

    static byte Add(byte over, byte under, float rest)
    {
        return (byte)Mathf.Min(255f, over + under * rest);
    }

    static Color32[] Render(Camera camera, RenderTexture target, Texture2D shot)
    {
        camera.targetTexture = target;
        camera.Render();
        RenderTexture.active = target;
        shot.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
        camera.targetTexture = null;
        RenderTexture.active = null;
        return shot.GetPixels32();
    }
}
