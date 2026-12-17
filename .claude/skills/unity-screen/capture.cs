using UnityEngine;
using UnityEngine.SceneManagement;

internal class CommandScript : IRunCommand
{
    public void Execute(ExecutionResult result)
    {
        var cam = Camera.main;
        var canvas = GameObject.Find("UI").GetComponent<Canvas>();
        var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var shot = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        int order = canvas.sortingOrder;
        float distance = canvas.planeDistance;
        try
        {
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
            System.IO.File.WriteAllBytes("Temp/screen.png", shot.EncodeToPNG());
        }
        finally
        {
            canvas.sortingOrder = order;
            canvas.worldCamera = null;
            canvas.planeDistance = distance;
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            cam.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(shot);
        }
        result.Log("Temp/screen.png saved, scene dirty: {0}", SceneManager.GetActiveScene().isDirty);
    }
}
