using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

// 플레이 모드에서 Temp/gif/f_000.jpg부터 한 장씩 찍는다. 끝나면 Temp/gif/done.txt가 생긴다.
// captureFramerate로 게임 시간을 한 장에 1/12초씩만 흘려, 찍는 데 오래 걸려도 움직임이 고르다.
internal class CommandScript : IRunCommand
{
    const int Frames = 132; // 12fps로 11초

    // 이 장면에서 누를 곳. 빈 땅이면 꽃, 작물이면 굴러간다. 작물 위치는 그때그때 다르니 찍기 전에 확인한다.
    static readonly (int frame, Vector2 point)[] Touches =
    {
        (10, new Vector2(-6f, -3.6f)),
        (40, new Vector2(3.8f, -2.4f)),
        (76, new Vector2(-1.8f, -4f)),
        (104, new Vector2(4.5f, 2.6f)),
    };

    public void Execute(ExecutionResult result)
    {
        System.IO.Directory.CreateDirectory("Temp/gif");
        var server = Object.FindAnyObjectByType<FarmServer>();
        server.StartCoroutine(Record(server));
        result.Log("recording");
    }

    static IEnumerator Record(FarmServer server)
    {
        var cycle = Object.FindAnyObjectByType<DayCycle>();
        var input = Object.FindAnyObjectByType<FarmInput>();
        float seconds = cycle.cycleSeconds;
        cycle.time = 0.38f;      // 낮에서 시작해
        cycle.cycleSeconds = 26f; // 11초 안에 노을을 지나 밤까지
        Time.captureFramerate = 12;
        var cam = Camera.main;
        var canvas = GameObject.Find("UI").GetComponent<Canvas>();
        var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var shot = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        for (int f = 0; f < Frames; f++)
        {
            foreach (var touch in Touches)
            {
                if (touch.frame == f)
                {
                    Touch(server, input, touch.point);
                }
            }
            yield return new WaitForEndOfFrame();
            int order = canvas.sortingOrder;
            float distance = canvas.planeDistance;
            cam.targetTexture = rt;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;
            canvas.sortingOrder = 5000;
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active = rt;
            shot.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            shot.Apply();
            System.IO.File.WriteAllBytes($"Temp/gif/f_{f:000}.jpg", shot.EncodeToJPG(92));
            canvas.sortingOrder = order;
            canvas.worldCamera = null;
            canvas.planeDistance = distance;
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            cam.targetTexture = null;
            RenderTexture.active = null;
        }
        Object.Destroy(rt);
        Object.Destroy(shot);
        Time.captureFramerate = 0;
        cycle.cycleSeconds = seconds;
        System.IO.File.WriteAllText("Temp/gif/done.txt", "ok");
    }

    // FarmInput.Press와 같은 일. 에디터에 포커스가 없으면 가짜 입력이 플레이 모드에 닿지 않아 직접 만든다.
    static void Touch(FarmServer server, FarmInput input, Vector2 p)
    {
        Object.Destroy(Object.Instantiate(input.rippleEffect, p, Quaternion.identity), 3f);
        Crop crop = server.CropAt(p);
        if (crop != null)
        {
            crop.Push(p);
        }
        else if (p.y < Crop.Back && p.y > Crop.Front - 0.8f)
        {
            GameObject bloom = Object.Instantiate(input.bloomEffect, p, Quaternion.identity);
            bloom.transform.localScale = Vector3.one * Crop.SizeAt(p.y);
            bloom.GetComponent<SortingGroup>().sortingOrder = Mathf.RoundToInt(-p.y * 100f);
            Object.Destroy(bloom, 8f);
        }
    }
}
